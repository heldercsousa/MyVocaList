# Queue Management — Design

> Draft, unshipped; revised in place 2026-12-17. Requirements: `requirements.md` (REQ-QUEUE-NN). All open questions are resolved (see `requirements.md § Decisions recorded`).

## Architecture

DRY Onion: Domain -> Infra -> Services -> UI. Business logic (promotion, rounds, ETA, undo, Ready-check branching) lives in Services only (REQ-QUEUE-48).

```
Domain    QueueMode enum (new), EventStatus enum (exists), QueueEntryStatus enum (exists; renamed to
          Waiting, Singing, Done, Absent, Removed, integers kept), Event, QueueEntry (Domain/Entities), result records
Infra     EF configuration, DbSet registration, migrations (drop legacy tables first, then add fields),
          IEventRepository / IQueueEntryRepository
Services  IEventService (event CRUD + lifecycle), IQueueService (entry operations by entryId),
          IQueueEstimateService, IQueueUndoService
UI        QueuePage (events CRUD list), EventFormPage, QueueLivePage (stage screen),
          QueuePerformancePage, add-singer / song-picker / Ready-check / confirmation SfBottomSheets
```

## Data model (base per Helder: newer `Domain/Entities/Event` + `QueueEntry`)

**Event** (existing fields kept: Id, VenueId, Name, ScheduledStartTime, ScheduledEndTime, ActualStartTime, ActualEndTime, Status, CreatedAt, ModifiedAt, Venue, QueueEntries). Changes:

| Field | Type | Note |
|-------|------|------|
| `Mode` | `QueueMode` (was string) | typed column, REQ-QUEUE-50 |
| `PausedAt` | `DateTime?` | set while Paused |
| `AccumulatedPausedSeconds` | `int` | sum of closed pauses; elapsed = now - ActualStart - paused |
| `StatsSingers`, `StatsPerformances`, `StatsAbsent` | `int?` | persisted at End (REQ-QUEUE-09) |
| `StatsElapsedSeconds` | `int?` | persisted at End |

**QueueEntry** (existing: Id, EventId, PersonId, SongId?, Position, Status, PerformanceStartTime?, PerformanceEndTime?, PerformanceDurationMinutes?, CreatedAt, ModifiedAt, navigations). Changes:

| Field | Type | Note |
|-------|------|------|
| `Round` | `int` (>= 1) | REQ-QUEUE-18, 19a |
| `IsReady` | `bool` (default false) | REQ-QUEUE-29, 31 |
| `PerformancePausedSeconds` | `int` | paused time inside this performance |
| `PerformanceDurationSeconds` | `int?` | replaces the minutes field (seconds precision for the average) |

`PerformanceDurationMinutes` is dropped by the migration (data is disposable).

**EF configuration (Infra):** `DbSet<Event>`, `DbSet<QueueEntry>` in `AppDbContext`; `Event.Mode` stored as int via enum conversion; `Event.Name` with `.UseCollation(CollationConstants.Default)`; index on (`VenueId`, `Name`) (non-unique); name uniqueness per venue and scheduled date is validated in `IEventService` with `EF.Functions.Collate` and tested (no shadow column); `QueueEntry` has a **unique filtered index** on (`EventId`, `PersonId`) WHERE `Status IN (Waiting, Singing)` (REQ-QUEUE-27a), an index on (`EventId`, `Status`, `Position`), FK `EventId` cascade delete, FK `PersonId` restrict, FK `SongId` set null. At most one Started or Paused event: enforced in `IEventService.StartAsync` inside a repository transaction (`IEventRepository.StartIfNoneRunningAsync`, check and update in one transaction) and tested (REQ-QUEUE-06a). There is deliberately NO database-level one-running-event guard (single device, single admin).
**Enum remap:** `QueueEntryStatus` already exists (Pending=0, Performing=1, Completed=2, Absent=3, Cancelled=4, with `HasDefaultValue(Pending)` and filtered index `[Status] <> 4` in `QueueEntryConfiguration`); it is renamed Waiting=0, Singing=1, Done=2, Absent=3, Removed=4 with the integers kept, the default becomes Waiting, and the unique filtered index is on `Status IN (0, 1)`. `EventStatus` exists unchanged; only `QueueMode` is new. Legacy `Event.Mode` "VideoKaraoke" maps to `MechanicalKaraoke`.
**Migrations (sequential-only), in this order:** (1) FIRST remove the legacy `Domain/Entity/Event.cs` and `EventParticipation` (entities, `EventConfiguration`, `EventParticipationConfiguration`, their existing `DbSet<Event> Events` / `DbSet<EventParticipation>` and all references, so only one `Event` type is mapped) and add the migration that drops the legacy `Events` and `EventParticipations` tables; (2) then register the newer `Event` (`QueueManagementEventConfiguration`, table `QueueManagementEvents`) and `QueueEntry` with their DbSets; (3) add the new fields above. Table names never clash: the legacy table is `Events`, the new one is `QueueManagementEvents`. No data migration.

## Entity-relationship model (MER)

```mermaid
erDiagram
    VENUE ||--o{ EVENT : hosts
    EVENT ||--o{ QUEUE_ENTRY : contains
    PERSON ||--o{ QUEUE_ENTRY : "sings as"
    SONG |o--o{ QUEUE_ENTRY : "chosen for"
    ARTIST ||--o{ SONG : performs
    VENUE {
        int Id PK
        string Name
        string City
        double Latitude
    }
    EVENT {
        int Id PK
        int VenueId FK
        string Name "unique per venue and date (service-validated)"
        datetime ScheduledStartTime "nullable"
        datetime ScheduledEndTime "nullable"
        datetime ActualStartTime "nullable"
        datetime ActualEndTime "nullable"
        EventStatus Status "Created Started Paused Finished"
        QueueMode Mode "PLANNED: was string"
        datetime PausedAt "PLANNED nullable"
        int AccumulatedPausedSeconds "PLANNED"
        int StatsSingers "PLANNED nullable"
        int StatsPerformances "PLANNED nullable"
        int StatsAbsent "PLANNED nullable"
        int StatsElapsedSeconds "PLANNED nullable"
    }
    QUEUE_ENTRY {
        int Id PK
        int EventId FK "cascade delete"
        int PersonId FK "restrict"
        int SongId FK "nullable, set null"
        int Round "PLANNED >= 1"
        int Position "contiguous 0..n-1 among Waiting"
        QueueEntryStatus Status "Waiting Singing Done Absent Removed"
        bool IsReady "PLANNED default false"
        datetime PerformanceStartTime "nullable"
        datetime PerformanceEndTime "nullable"
        int PerformancePausedSeconds "PLANNED"
        int PerformanceDurationSeconds "PLANNED nullable, replaces minutes"
    }
    PERSON {
        int Id PK
        string FullName
        int Participations
        int Absences
    }
    SONG {
        int Id PK
        int ArtistId FK
        string Title
    }
    ARTIST {
        int Id PK
        string Name
    }
```

Legacy `Domain/Entity/Event` and `EventParticipation` are removed first (T-020) and are not in the diagram; the table is `QueueManagementEvents`. Unique filtered index on QueueEntry (`EventId`, `PersonId`) WHERE `Status IN (Waiting, Singing)`.

**Reading guide**
- A venue hosts many events; an event belongs to exactly one venue.
- An event is one night. Only one event may be running (Started or Paused) at any time.
- A queue entry is one turn of one person in one event; a person has many entries across rounds.
- A person has at most one active entry (Waiting or Singing) per event, so nobody is queued twice at once.
- When a singer finishes, a new Waiting entry (round + 1, no song) is appended for them.
- The song is optional and chosen later; Done entries keep the song that was sung.
- A song belongs to one artist; deleting history is never needed, entries keep their song.
- Ready is a flag on the entry; only the first Waiting entry shows it.
- Position orders only the Waiting entries; Singing, Done, Absent and Removed keep history.

| Invariant | Diagram element | REQ |
|-----------|-----------------|-----|
| One Started or Paused event | EVENT.Status | REQ-QUEUE-06a |
| One active entry per person per event | QUEUE_ENTRY unique filtered index | REQ-QUEUE-27a |
| Round starts at 1, rises per return | QUEUE_ENTRY.Round | REQ-QUEUE-18, 19a |
| Ready is stored; reset on reorder | QUEUE_ENTRY.IsReady | REQ-QUEUE-29, 31 |
| Mode is a typed enum | EVENT.Mode | REQ-QUEUE-50 |
| Stats persisted at End | EVENT.Stats* | REQ-QUEUE-09 |
| At most one Singing entry per event | QUEUE_ENTRY.Status | design Invariants |
| Waiting positions contiguous | QUEUE_ENTRY.Position | design Invariants |

## Interfaces

Service returns follow `(bool success, string message, T? entity)`; no exception for business failures. Result records live in Domain.

```csharp
public enum PromotionOutcome { Promoted, NeedsReadyDecision, NothingToPromote, NothingToMove, Blocked }
public sealed record PromotionResult(PromotionOutcome Outcome, int? PromotedEntryId, int? CandidateEntryId, string? Message);
public sealed record QueueSnapshot(
    int EventId, EventStatus Status, int Round, QueueEntryView? NowSinging,
    IReadOnlyList<QueueEntryView> Waiting, IReadOnlyList<QueueEntryView> Done, IReadOnlyList<QueueEntryView> Absent,
    int WaitingCount, int DoneCount, int AbsentCount, TimeSpan Elapsed, DateTime? EstimatedCompletion, bool CanUndo);
public sealed record QueueEntryView(int EntryId, int PersonId, string PersonName, int Round, int Position,
    bool IsReady, int? SongId, string? SongTitle, string? ArtistName, DateTime? PerformanceStartTime, TimeSpan? Duration);

public interface IEventService
{
    Task<(bool success, string message, Event? entity)> CreateAsync(EventInput input, CancellationToken ct = default);
    Task<(bool success, string message, Event? entity)> UpdateAsync(int eventId, EventInput input, CancellationToken ct = default);
    Task<(bool success, string message)> DeleteAsync(int eventId, CancellationToken ct = default);   // REQ-04, 04a
    Task<(bool success, string message, Event? entity)> StartAsync(int eventId, CancellationToken ct = default);   // REQ-06, 06a
    Task<(bool success, string message, Event? entity)> PauseAsync(int eventId, CancellationToken ct = default);   // REQ-07
    Task<(bool success, string message, Event? entity)> ResumeAsync(int eventId, CancellationToken ct = default);  // REQ-08
    Task<(bool success, string message, Event? entity)> FinishAsync(int eventId, CancellationToken ct = default);  // REQ-09 ("End event")
    Task<(bool success, string message, Event? entity)> GetAsync(int eventId, CancellationToken ct = default);
}
public sealed record EventInput(string Name, int VenueId, DateTime ScheduledStart, DateTime ScheduledEnd, QueueMode Mode);

public interface IQueueService
{
    Task<(bool success, string message, QueueEntry? entity)> AddSingerAsync(int eventId, int personId, CancellationToken ct = default);          // REQ-26, 27a, 19a
    Task<(bool success, string message, QueueEntry? entity)> AddNewSingerAsync(int eventId, string name, CancellationToken ct = default);        // REQ-27 (uses IPersonService.CreatePersonAsync)
    Task<(bool success, string message, PromotionResult? result)> PromoteNextAsync(int eventId, CancellationToken ct = default);                  // REQ-28, 30, 41
    Task<(bool success, string message, PromotionResult? result)> FinishSingerAsync(int entryId, CancellationToken ct = default);                 // REQ-18, 28
    Task<(bool success, string message, PromotionResult? result)> MarkAbsentAsync(int entryId, CancellationToken ct = default);                   // REQ-21, 42
    Task<(bool success, string message, PromotionResult? result)> MoveToEndOfNext3Async(int entryId, CancellationToken ct = default);             // REQ-30, 30b
    Task<(bool success, string message)> RemoveAsync(int entryId, CancellationToken ct = default);                                                // REQ-20
    Task<(bool success, string message)> MoveAsync(int entryId, int newIndex, CancellationToken ct = default);                                    // REQ-32, 32a..32c (up/down are index +/-1)
    Task<(bool success, string message)> MoveToEndAsync(int entryId, CancellationToken ct = default);                                             // REQ-32c, 42, 42a
    Task<(bool success, string message)> SetReadyAsync(int entryId, bool isReady, CancellationToken ct = default);                                // REQ-29
    Task<(bool success, string message)> SetSongAsync(int entryId, int? songId, CancellationToken ct = default);                                  // REQ-34, 35
    Task<QueueSnapshot> GetSnapshotAsync(int eventId, DateTime now, CancellationToken ct = default);                                              // REQ-11..16, 19
}

public sealed record EstimateInput(
    EventStatus Status, DateTime? PausedAt, int WaitingCount, bool IsSinging,
    DateTime? SingingStart, int SingingPausedSeconds, IReadOnlyList<int> DoneDurationSeconds);

public interface IQueueEstimateService     // pure function, no repository access; testable with plain inputs
{
    DateTime? GetEstimate(EstimateInput input, DateTime now);   // null => placeholder; REQ-22, 22a, 22b, 23, 24, 45
}

public enum UndoActionKind { Finish, Absent, Move, Remove, Add }   // REQ-38

public interface IQueueUndoService          // registered Singleton (holds in-memory state)
{
    void Capture(int eventId, UndoActionKind kind, IReadOnlyList<QueueEntry> before,
                 IReadOnlyList<int>? createdEntryIds = null, bool extendsPrevious = false);  // called inside each undoable IQueueService method
    bool CanUndo(int eventId);
    Task<(bool success, string message)> UndoAsync(int eventId, CancellationToken ct = default);  // REQ-39, 39a
    void Clear(int eventId);                                                                      // REQ-40
}
```

`PromotionResult` branching: `FinishSingerAsync`/`MarkAbsentAsync`/`PromoteNextAsync` return `Promoted` (entry now Singing), `NeedsReadyDecision` (Next 1 not Ready; `CandidateEntryId` set; UI opens the Ready-check sheet), `NothingToPromote` (empty stage) or `Blocked` (Paused or not Started, `Message` set). The UI never decides; it renders the outcome. After the admin chooses "Move to end of Next 3", the UI calls `MoveToEndOfNext3Async(entryId)`, which moves and re-evaluates and returns the next `PromotionResult`; the sheet is shown again if needed. When Next 1 is the only Waiting entry and not Ready, `MoveToEndOfNext3Async` moves nothing and returns `PromotionOutcome.NothingToMove` (REQ-QUEUE-30b); the Service also returns `NeedsReadyDecision` with a changed `CandidateEntryId` only when a different entry became Next 1, so the loop-avoidance rule lives in the Service and the UI only renders the outcome (NothingToMove: close the sheet and show "Tick Ready or add another singer" in the feedback line). `kind` tells Undo how to revert: Finish restores the Done entry to Singing and deletes the appended next-round entry (listed in `createdEntryIds`); Absent of the Singing entry restores Singing and any promoted entry to Waiting; Add deletes the entries in `createdEntryIds` and closes the gaps; Move and Remove restore `before`. `extendsPrevious` makes Finish plus the following move one undo unit (REQ-QUEUE-38a).

`IQueueEstimateService` is a pure function: `GetSnapshotAsync` loads the data, builds an `EstimateInput` and calls it. "Frozen while Paused" (REQ-QUEUE-23) is computed from the stored paused seconds and `PausedAt`: while Paused the estimate substitutes `PausedAt` for `now` (the open pause is `now - PausedAt`), so the displayed completion time is constant while Paused and shifts later by exactly the paused duration on resume.

`MarkAbsentAsync` on a Waiting entry marks it Absent and returns `PromotionOutcome.NothingToPromote` (no promotion); on the Singing entry it follows the promotion rules (REQ-QUEUE-21, 28, 42). `PerformancePausedSeconds` is written on resume (closed pause added to the Singing entry) and on finish (open pause closed first). Ending an event with someone Singing marks that entry Done and appends no next-round entry (REQ-QUEUE-09).

`IQueueUndoService` is Singleton but depends on scoped repositories: it creates a scope per call through `IServiceScopeFactory` and resolves them inside it, so it holds no captive scoped dependency. Undoing an Add deletes the entry and closes the position gaps (REQ-QUEUE-39).

## DI registration (`MauiProgram.cs`; services in T-040, pages per UI task)

| Type | Lifetime | Reason |
|------|----------|--------|
| `IEventRepository`, `IQueueEntryRepository` | Scoped | repositories |
| `IEventService`, `IQueueService`, `IQueueEstimateService` | Scoped | services (registered in T-040, Phase 3b) |
| `IQueueUndoService` | **Singleton** | holds the in-memory undo target across scopes; cleared on restart (REQ-QUEUE-39b); creates a scope per call via `IServiceScopeFactory` (no captive dependency) |
| `QueuePage`, `EventFormPage`, `QueueLivePage`, `QueuePerformancePage` and their ViewModels | Transient | pages; each UI task registers its own page and ViewModel (T-041, T-042, T-045, T-053). `MauiProgram.cs` is sequential-only: the UI tasks run one at a time for this file (single writer per task, never in parallel) |

## Page structure

### QueuePage (events list)
`CrudListViewModelBase`, shimmer flag, MD3 FAB to `EventFormPage`, tap row -> `QueueLivePage`; row menu: Edit (offered ONLY while the event is Created, REQ-QUEUE-02a), Delete (`SfBottomSheet` confirmation)..

### EventFormPage
`SafeAreaEdges="All"` (text input). Fields: name (text), venue (existing venue picker pattern), scheduled start/end (Syncfusion date/time pickers), mode (`SfSegmentedControl` or radio, two options). Inline validation messages per `requirements.md § Validation rules`. Save is a filled button.

### QueueLivePage (stage screen), top to bottom
`SafeAreaEdges="Container"`.
1. **Top app bar:** event name, overflow menu with Pause / Resume / End event (REQ-QUEUE-17b).
2. **Header:** status chip, elapsed, Estimated completion, round, Waiting / Done / Absent counts.
3. **Now Singing card** (adapted `CurrentSingerCard`): singer, song, timer; Finish, Absent, Change song as `SfButton`s. Tap body opens `QueuePerformancePage`.
4. **Up Next** (`SfListView`): positions 1 to 3 highlighted with badge; "Ready" `SfCheckBox` on Next 1; swipe (`SfListView` swipe templates) for Absent / Move to end; reorder per T-001 (drag, or per-row Move up / Move down / Move to end).
5. **Expandable sections** (Syncfusion Toolkit expander, or `SfListView` groups if T-002 finds the expander unavailable): Later, Done, Absent.
6. **Feedback line:** inline text for transient messages (REQ-QUEUE-47).
7. **Bottom app bar:** add-singer (icon button), Undo (icon button), primary filled `SfButton` (Start event / Finish / Start singer / Next singer, >= 56 dp).

Screen awake while Started (REQ-QUEUE-43).

### QueuePerformancePage
Large Finish / Absent / Change song `SfButton`s, timer. Mechanical Karaoke: video host navigating to `YouTubePlayerPage` (`Routes.YouTubePlayer`, query `v`) when the song has a video id; Bandokê: song title/artist and a lyrics area, no video panel (REQ-QUEUE-17, 17a).

### Sheets (`SfBottomSheet`)
Add-singer (text field + match list + "Add <name>"), song picker (search + list + "No song"), Ready-check ("Move to end of Next 3" / "Cancel"), confirmations (delete event, end event).

## Interaction flows

- **Finish:** tap Finish -> `FinishSingerAsync` marks Done, appends Waiting (round+1), captures undo -> result: `Promoted` -> timer shows; `NeedsReadyDecision` -> Ready-check sheet; "Move to end of Next 3" -> `MoveToEndOfNext3Async` (same undo unit); dismiss -> no change (REQ-QUEUE-30a); `NothingToPromote` -> empty stage; `Blocked` -> message.
- **Start event vs promote:** "Start event" calls `IEventService.StartAsync` only; the first singer is promoted by "Start singer" -> `PromoteNextAsync`.
- **Add singer:** sheet -> type -> pick match or "Add <name>" -> append -> close.
- **Undo:** tap -> `UndoAsync` -> restores snapshot -> clears target.
- **Pause/resume:** timers derive from persisted timestamps minus accumulated paused seconds; no in-memory-only clock.

## State machines

Entry: `Waiting -> Singing -> Done | Absent`; `Waiting -> Absent`; `Waiting -> Removed`; guard: Waiting -> Singing only from the first Waiting position and only if the event is Started. Event: `Created -> Started <-> Paused -> Finished`; Created -> Started rejected while another event is Started or Paused.

## Invariants and postconditions

- At most one entry is Singing per event.
- At most one Waiting or Singing entry per (event, person) (unique filtered index).
- Waiting positions are contiguous 0..n-1 after every operation.
- Round of a person's entries is strictly increasing in creation order.
- The undo store holds at most one undo unit per event; lost on restart.
- A Finished event never changes.
- At most one event is Started or Paused.
- After Finish of a person who was not removed, exactly one new Waiting entry for them exists.

## Key decisions

### Decision: Each round is a new entry row
**Chosen approach:** Finish keeps the Done entry and creates a fresh Waiting entry with round+1.
**Alternatives considered:** reusing one row and resetting status (loses per-performance history).
**Reversibility:** Reversible with effort.
**Rationale:** Duration and song per performance stay queryable.

### Decision: Newer Event + QueueEntry is the base; legacy retired
**Chosen approach:** register the newer entities; migration drops the legacy tables.
**Alternatives considered:** keep legacy (it lacks queue concepts); migrate data (data is disposable).
**Reversibility:** Reversible with effort.
**Rationale:** Helder's decision, 2026-12-17.

### Decision: Undo is an in-memory single undo unit
**Chosen approach:** `IQueueUndoService` (Singleton) keeps the pre-change state of the affected entries.
**Alternatives considered:** persisted undo log (not requested).
**Reversibility:** Easily reversible.
**Rationale:** One-level decision; restart drops Undo, queue state is persisted (REQ-QUEUE-33, 39b).

### Decision: Ready is a stored flag on the entry
**Chosen approach:** bool on `QueueEntry`, reset when the admin moves that entry.
**Alternatives considered:** transient UI state (lost on resume, cannot be undone).
**Reversibility:** Easily reversible.
**Rationale:** Required by Undo and promotion logic in Services.

### Decision: QueueMode is a real enum
**Chosen approach:** `QueueMode { MechanicalKaraoke, Bandoke }` as a typed column.
**Alternatives considered:** free string, rejected as untestable.
**Reversibility:** Reversible with effort (migration).
**Rationale:** Helder's decision.

### Decision: Drag-reorder is spike-gated with conditional fallback
**Chosen approach:** spike T-001 tests `SfListView` drag-and-drop; if it fails, move up / down / to end (REQ-QUEUE-32a..32c).
**Alternatives considered:** committing to `SfListView` drag now (unverified in this app).
**Reversibility:** Easily reversible before UI tasks start.
**Rationale:** Helder's decision; spike failure still escalates to Helder per workflow Rule 1 only if the fallback also proves unworkable.

### Decision: Reuse `CurrentSingerCard`
**Chosen approach:** adapt it for the Now Singing card while it has no consumers.
**Alternatives considered:** a new component.
**Reversibility:** Easily reversible.
**Rationale:** Helder's decision; it is governed once a second consumer binds, then added to `component-safety-gate.md` in the same commit.

## Governance notes

- UI Component Priority: Syncfusion first; stock MAUI only where Syncfusion has no equivalent. No DevExpress.
- Confirmations and pickers: `SfBottomSheet`. Feedback: inline text; snackbar only if T-002 finds one.
- MD3 terms: filled button, bottom app bar, top app bar, FAB, expandable section, chip.
- Loading follows the Venues pattern (`CrudListViewModelBase`, off UI thread, shimmer).
