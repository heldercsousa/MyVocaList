# Queue Management — Design

> Implemented, pending close-out; revised in place 2026-12-17 and 2026-12-21. Requirements: `requirements.md` (REQ-QUEUE-NN). All open questions are resolved (see `requirements.md § Decisions recorded`).

## Architecture

DRY Onion: Domain -> Infra -> Services -> UI. Business logic (promotion, rounds, ETA, undo, Ready-check branching) lives in Services only (REQ-QUEUE-48).

```
Contracts QueueMode enum (new, `Contracts/Enums`); Domain EventStatus enum (exists), QueueEntryStatus enum (exists; renamed to
          Waiting, Singing, Done, Absent, Removed, integers kept), Event, QueueEntry (Domain/Entities), result records
Infra     EF configuration (DbSets already exist), migrations (M1 drop legacy + Venue repoint, then M2 add fields),
          IEventRepository / IQueueEntryRepository
Services  IEventService (event CRUD + lifecycle), IQueueService (entry operations by entryId),
          IQueueEstimateService, IQueueUndoService
UI        QueuePage (events CRUD list), EventFormPage, QueueLivePage (stage screen),
          QueuePerformancePage, add-singer / song-picker / Ready-check / confirmation SfBottomSheets
```

## Data model (base per Helder: newer `Domain/Entities/Event` + `QueueEntry`)

**Ground truth (2026-12-18, `Infra/Migrations/AppDbContextModelSnapshot.cs`, `Infra/AppDbContext.cs`, `Infra/EntityEFConfig/*`):** BOTH Event types are already mapped today. `AppDbContext` has `DbSet<Event> Events` + `DbSet<EventParticipation>` (legacy `Domain/Entity`) AND `DbSet<QueueManagementEvent> QueueManagementEvents` + `DbSet<QueueManagementQueueEntry> QueueEntries` (using-aliases of `Domain/Entities`), with all four configurations applied; the snapshot holds all four tables. No code reads or writes either pair except `Venue.Events` (legacy, used by the venue list count and the venue delete guard, see REQ-QUEUE-51). `Person.Participations` / `Absences` are columns nobody increments. Whether the dev database holds rows in these tables was not verified; the plan assumes none.

**Event** (table `QueueManagementEvents`; exists; fields kept: Id, VenueId, Name `TEXT(100)` with `NOCASE_NOACCENT`, ScheduledStartTime?, ScheduledEndTime?, ActualStartTime?, ActualEndTime?, Status `int` default 0, CreatedAt, ModifiedAt, `Venue`, `QueueEntries`). Changes:

| Field | Type | Note |
|-------|------|------|
| `Mode` | `QueueMode` stored as `INTEGER` default 0 (was `TEXT(50)` default `'VideoKaraoke'`) | typed column, REQ-QUEUE-50 |
| `PausedAt` | `DateTime?` | set while Paused |
| `AccumulatedPausedSeconds` | `int` default 0 | sum of closed pauses; End folds an open pause in first; elapsed = now - ActualStart - paused |
| `VenueId` FK | `OnDelete` Restrict (was Cascade) | **[Claude call]** a venue never silently deletes its events and their entries (REQ-QUEUE-51) |
| `Venue.Events` | repointed to `Domain/Entities/Event` | **[Claude call]** the venue list count and delete guard keep working after the legacy type goes (REQ-QUEUE-51) |

Dropped from the earlier draft: the four `Stats*` columns. They are derivable (counts from entries, elapsed from the three timing columns) and the Finished screen already shows them through `GetSnapshotAsync` (REQ-QUEUE-09, 11). **[Claude call]**

**QueueEntry** (table `QueueEntries`; exists; fields kept: Id, EventId, PersonId, SongId?, Position, Status `int`, PerformanceStartTime?, PerformanceEndTime?, CreatedAt, ModifiedAt, navigations). Changes:

| Field | Type | Note |
|-------|------|------|
| `Round` | `int` default 1 (>= 1) | REQ-QUEUE-18, 19a, 53 |
| `IsReady` | `bool` default false | REQ-QUEUE-29, 31 |
| `PerformancePausedSeconds` | `int` default 0 | paused time inside this performance |
| `PerformanceDurationSeconds` | `int?` | written once at Finish / End = end - start - paused; replaces `PerformanceDurationMinutes` (dropped) so SQL can average per song or person without date arithmetic |

**EF configuration (Infra):** the DbSets already exist (no registration task). `Event.Mode` stored as integer by EF's default enum mapping (no explicit `HasConversion`) with `HasDefaultValue(QueueMode.MechanicalKaraoke)`; `Event.Name` keeps `.UseCollation(CollationConstants.Default)`. `QueueManagementEventConfiguration` gets `HasOne(Venue).WithMany(v => v.Events)` with `DeleteBehavior.Restrict`. The existing unique filtered index `IX_QueueManagementEvents_UniqueName` on (`VenueId`, `Name`, `ScheduledStartTime`) WHERE `[Status] <> 3` is KEPT as a collation-based backstop against exact duplicates **[Claude call]** (it replaces the earlier plan for a plain non-unique (`VenueId`, `Name`) index); the per-date rule ("same name, venue and calendar date") is validated in `IEventService` with `EF.Functions.Collate` and a start-of-day range comparison (no C# normalization, no shadow column) and is tested. `QueueEntry`: default `HasDefaultValue(Waiting)`; FK `EventId` changes from Cascade to **Restrict** **[Claude call]**, `PersonId` stays Restrict, `SongId` stays SetNull (pointer only); indexes: unique filtered (`EventId`, `PersonId`) WHERE `Status IN (0, 1)` replaces `IX_QueueEntries_UniquePersonPerEvent` (`[Status] <> 4` would block the Done + next-round pair); NEW unique (`EventId`, `PersonId`, `Round`) (REQ-QUEUE-53); (`EventId`, `Status`, `Position`) replaces the two prefix-covered indexes `IX_QueueEntries_EventPosition` and `IX_QueueEntries_EventStatus`; `PersonId` and `SongId` indexes kept (history by person and by song). At most one Started or Paused event: enforced in `IEventService.StartAsync` inside a repository transaction (`IEventRepository.StartIfNoneRunningAsync`) and tested (REQ-QUEUE-06a); deliberately NO database-level guard (single device, single admin). The legacy `QueueActive` flag is NOT carried over: "running" is derived from `Status`.

**Enum remap:** `QueueEntryStatus` already exists (Pending=0, Performing=1, Completed=2, Absent=3, Cancelled=4); it is renamed Waiting=0, Singing=1, Done=2, Absent=3, Removed=4 with the integers kept (no data change), default Waiting. `EventStatus` exists unchanged; only `QueueMode` is new.

**Migrations (sequential-only: `Migrations/*`, `AppDbContext.cs`, one writer), in this order:**
1. **M1 (T-020):** remove the legacy `Domain/Entity/Event.cs` and `EventParticipation` (entities, both configurations, both DbSets and every reference); repoint `Venue.Events` and `VenueRepository` to the new `Event`; set the Venue FK to Restrict; the migration drops `Events` and `EventParticipations` and rebuilds `QueueManagementEvents` for the FK change. Table names never clash (`Events` vs `QueueManagementEvents`).
2. **M2 (T-022):** the `QueueEntries.EventId` FK rebuilt from Cascade to Restrict (SQLite table rebuild), `Mode` text to integer, the new columns, `PerformanceDurationMinutes` dropped, the index changes above. It first runs `DELETE FROM QueueEntries; DELETE FROM QueueManagementEvents;` (these tables have no writers; data is disposable) so no `'VideoKaraoke'` text can remain in an integer column. **[Claude call]** An integration migration test (real SQLite, precedent `PersonBirthDayMonthMigrationTests`) proves M2 applies on a database that already holds an old-shape row.

> **NOTE (2026-12-20):** implementation used ONE combined migration `20261220011012_RetireLegacyEventAndRestrictVenueFk` instead of M1 + M2 (see task-log.md section 3). Original text above is unchanged.
No data migration beyond that. `Person.Participations` / `Absences` stay in the schema for now (see Data storage review).

## Entity-relationship model (MER)

Real table and column names from `AppDbContextModelSnapshot.cs` (2026-12-18). Tag in each entity title: **exists** (unchanged), **gets new columns** (changed by this feature), **dropped** (legacy, removed by M1). `PLANNED` in a comment marks a column or rule that does not exist yet. Unrelated tables not drawn: `BackupHistories`, `SystemConfigurations`. All `TEXT` name-like columns use `NOCASE_NOACCENT` collation.

```mermaid
erDiagram
    Venues ||--o{ QueueManagementEvents : hosts
    QueueManagementEvents ||--o{ QueueEntries : contains
    People ||--o{ QueueEntries : "sings as"
    Songs |o--o{ QueueEntries : "chosen for"
    Artists ||--o{ Songs : "original artist"
    Artists ||--o{ Catalog : performs
    Songs ||--o{ Catalog : "performed by"
    Songs ||--o{ SongKaraokeUrls : "has videos"
    Venues ||--o{ Events : "legacy hosts"
    Events ||--o{ EventParticipations : "legacy has"
    People ||--o{ EventParticipations : "legacy has"

    Venues["Venues (exists)"] {
        INTEGER Id PK
        TEXT Name "max 60"
        TEXT ImageUrl "nullable max 500"
        TEXT AddressLine1 "nullable"
        TEXT AddressLine2 "nullable"
        TEXT City "nullable"
        TEXT Region "nullable"
        TEXT PostalCode "nullable"
        TEXT Country "nullable"
        REAL Latitude "nullable"
        REAL Longitude "nullable"
    }
    QueueManagementEvents["QueueManagementEvents (gets new columns)"] {
        INTEGER Id PK
        INTEGER VenueId FK "PLANNED delete Restrict, was Cascade"
        TEXT Name "max 100, unique with VenueId and ScheduledStartTime while Status not 3"
        TEXT ScheduledStartTime "nullable"
        TEXT ScheduledEndTime "nullable"
        TEXT ActualStartTime "nullable"
        TEXT ActualEndTime "nullable"
        INTEGER Status "EventStatus 0 Created 1 Started 2 Paused 3 Finished"
        INTEGER Mode "PLANNED QueueMode 0 Mechanical 1 Bandoke, today TEXT VideoKaraoke"
        TEXT PausedAt "PLANNED nullable"
        INTEGER AccumulatedPausedSeconds "PLANNED default 0"
        TEXT CreatedAt "default CURRENT_TIMESTAMP"
        TEXT ModifiedAt "default CURRENT_TIMESTAMP"
    }
    QueueEntries["QueueEntries (gets new columns)"] {
        INTEGER Id PK
        INTEGER EventId FK "PLANNED delete Restrict, was Cascade"
        INTEGER PersonId FK "restrict"
        INTEGER SongId FK "nullable, set null"
        INTEGER Round "PLANNED default 1, unique with EventId and PersonId"
        INTEGER Position "contiguous 0..n-1 among Waiting"
        INTEGER Status "0 Waiting 1 Singing 2 Done 3 Absent 4 Removed, today named Pending Performing Completed Absent Cancelled"
        INTEGER IsReady "PLANNED bool default 0"
        TEXT PerformanceStartTime "nullable"
        TEXT PerformanceEndTime "nullable"
        INTEGER PerformancePausedSeconds "PLANNED default 0"
        INTEGER PerformanceDurationSeconds "PLANNED nullable"
        INTEGER PerformanceDurationMinutes "DROPPED by M2"
        TEXT CreatedAt "default CURRENT_TIMESTAMP"
        TEXT ModifiedAt "default CURRENT_TIMESTAMP"
    }
    People["People (exists, counters unused)"] {
        INTEGER Id PK
        TEXT ExternalId "nullable Guid, unique"
        TEXT FullName "max 250"
        TEXT Email "nullable max 100, unique"
        INTEGER BirthDay "nullable 1 to 31"
        INTEGER BirthMonth "nullable 1 to 12"
        INTEGER Participations "default 0, nothing increments it"
        INTEGER Absences "default 0, nothing increments it"
    }
    Songs["Songs (exists)"] {
        INTEGER Id PK
        INTEGER ArtistId FK "original artist, cascade"
        TEXT Title "max 250, unique with ArtistId"
        TEXT Lyrics "nullable max 10000"
        TEXT LyricsOrigin "nullable"
        TEXT ExternalProvider "nullable, unique with ExternalId"
        TEXT ExternalId "nullable"
        TEXT ImageUrl "nullable"
        TEXT CreatedAt
        TEXT UpdatedAt
    }
    Artists["Artists (exists)"] {
        INTEGER Id PK
        TEXT Name "max 60, unique"
        TEXT ExternalProvider "nullable"
        TEXT ExternalId "nullable, unique"
        TEXT ImageUrl "nullable"
        TEXT PhotoCredit "nullable"
        TEXT PhotoLicenseUrl "nullable"
        INTEGER PhotoDeclined "default 0"
        TEXT CreatedAt
        TEXT UpdatedAt
    }
    Catalog["Catalog (exists)"] {
        INTEGER ArtistId PK "FK cascade, performer"
        INTEGER SongId PK "FK cascade"
    }
    SongKaraokeUrls["SongKaraokeUrls (exists)"] {
        INTEGER SongId PK "FK cascade"
        TEXT VideoId PK "max 11"
        INTEGER PlayCount "default 0"
        INTEGER DurationSeconds "nullable"
        TEXT LastUsedAt "nullable"
        TEXT AddedAt "default CURRENT_TIMESTAMP"
        TEXT Label "nullable"
        TEXT Title "nullable"
        TEXT ThumbnailUrl "nullable"
    }
    Events["Events (DROPPED by M1, legacy)"] {
        INTEGER Id PK
        INTEGER VenueId FK "restrict"
        TEXT EventDate "date"
        TEXT EventName "max 50"
        INTEGER QueueActive "default 0"
    }
    EventParticipations["EventParticipations (DROPPED by M1, legacy)"] {
        INTEGER Id PK
        INTEGER EventId FK "restrict"
        INTEGER PersonId FK "restrict"
        INTEGER Status "0 Absent 1 Present"
        TEXT Timestamp
    }
```

Indexes after M2: `QueueEntries` unique (`EventId`, `PersonId`) WHERE `Status IN (0, 1)`; unique (`EventId`, `PersonId`, `Round`); (`EventId`, `Status`, `Position`); `PersonId`; `SongId`. `QueueManagementEvents` unique (`VenueId`, `Name`, `ScheduledStartTime`) WHERE `Status <> 3` (kept).

**Reading guide**
- A venue hosts many events; an event belongs to exactly one venue; a venue that hosts events cannot be deleted (guard + Restrict).
- Delete behavior (final): `QueueManagementEvents.VenueId` Restrict, `QueueEntries.EventId` Restrict, `QueueEntries.PersonId` Restrict, `QueueEntries.SongId` SetNull (pointer only). Nothing cascades from or into event data. An event can be deleted only while Created with zero entries.
- An event is one night. Only one event may be running (Started or Paused) at any time; "running" is the status, there is no stored flag.
- A queue entry is one turn of one person in one event; a person has many entries across rounds.
- A person has at most one active entry (Waiting or Singing) per event, and never two entries with the same round.
- When a singer finishes, a new Waiting entry (round + 1, no song) is appended for them.
- The song is optional and chosen later; Done entries keep the song that was sung. A song has one original artist (`Songs.ArtistId`) and any number of performers through `Catalog`; the entry stores only the song.
- The performance view reads the song's video from `SongKaraokeUrls`; the queue never writes there.
- Ready is a flag on the entry; only the first Waiting entry shows it.
- Position orders only the Waiting entries; Singing, Done, Absent and Removed keep history. Waiting entries still Waiting when the event ends stay Waiting (never reached).
- Participation and absence counts of a person are derived from their entries (Done, Absent); the stored `People` counters are not maintained.

| Invariant | Diagram element | REQ |
|-----------|-----------------|-----|
| One Started or Paused event | QueueManagementEvents.Status | REQ-QUEUE-06a |
| One active entry per person per event | QueueEntries unique filtered index | REQ-QUEUE-27a |
| Round starts at 1, rises per return, unique per person per event | QueueEntries.Round + unique index | REQ-QUEUE-18, 19a, 53 |
| Ready is stored; reset on reorder | QueueEntries.IsReady | REQ-QUEUE-29, 31 |
| Mode is a typed enum | QueueManagementEvents.Mode | REQ-QUEUE-50 |
| Stats derived, not stored | entries + Actual/Accumulated columns | REQ-QUEUE-09, 11 |
| Event with activity cannot be deleted | service rule + QueueManagementEvents -> QueueEntries Restrict | REQ-QUEUE-04, 56 |
| Venue with events cannot vanish | Venues -> QueueManagementEvents Restrict | REQ-QUEUE-51 |
| Person with entries cannot be deleted | People -> QueueEntries Restrict | REQ-QUEUE-52 |
| History kept | QueueEntries rows | REQ-QUEUE-55 |
| At most one Singing entry per event | QueueEntries.Status | design Invariants |
| Waiting positions contiguous | QueueEntries.Position | design Invariants |

## Data storage review

Compared: the legacy model (`Events` + `EventParticipations` + `People` counters), the newer model as it exists (`QueueManagementEvents` + `QueueEntries`), the earlier draft of this spec, and the final decision. Needs applied: live queue, rounds, estimate from average duration, undo, singer history across events (a project rule: person and song performance history feeds future suggestions and must not be lost), a single device, disposable data, the SQLite and collation rules (no C#-side normalization).

**Verdict on the two Event entities:** they aim at the same thing (one karaoke night at a venue) but are not equal. The legacy one is a bare header (date, name, a running flag) whose only link to people is a per-event Present/Absent log; the newer one carries schedule, actual times, status and a real queue (`QueueEntries`). The newer one is a superset in intent, so it is the base and the legacy pair is dropped, after absorbing the good ideas listed in (c).

### (a) Legacy Event vs new Event vs final

| Concept | Legacy `Events` | New `QueueManagementEvents` | Final |
|---------|-----------------|-----------------------------|-------|
| Table | `Events` | `QueueManagementEvents` | `QueueManagementEvents` (rename not worth the churn) |
| Name | `EventName` nvarchar(50) | `Name` TEXT(100), trimmed, `NOCASE_NOACCENT` | new (100 matches the validation rule) |
| When | `EventDate` (a date) | `ScheduledStartTime`, `ScheduledEndTime` (nullable) | new; the date rule is validated per calendar date in the service |
| Actual times | none | `ActualStartTime`, `ActualEndTime` | new |
| Running flag | `QueueActive` bool | `Status` (Created, Started, Paused, Finished) | `Status` only; a second flag could disagree with it |
| Mode | none | `Mode` TEXT(50) default `'VideoKaraoke'` | `QueueMode` INTEGER |
| Pause tracking | none | none | `PausedAt`, `AccumulatedPausedSeconds` |
| Completion stats | none | none (draft had 4 columns) | derived, not stored |
| Venue FK delete | Restrict | Cascade | Restrict (legacy was right) |
| Venue navigation | `Venue.Events` (legacy type) | none | `Venue.Events` repointed to the new type |
| People link | `EventParticipations` (Present/Absent + Timestamp) and `People.Participations`/`Absences` counters | `QueueEntries` | `QueueEntries` only; counts derived |
| Unique name rule | none | unique (`VenueId`, `Name`, `ScheduledStartTime`) WHERE Status <> 3 | kept as backstop; service adds the per-date rule |
| Audit columns | none | `CreatedAt`, `ModifiedAt` (defaults, not auto-updated: the repository sets `ModifiedAt` on every write; the framework hook was not verified) | new |

### (b) Decision log

| Item | Existing | Earlier draft | Final | Why |
|------|----------|---------------|-------|-----|
| Base model | two Event types, both mapped | newer Event + QueueEntry | unchanged (Helder) | superset in intent |
| `Mode` | TEXT(50) `'VideoKaraoke'` | enum, int | enum, int, default MechanicalKaraoke | enum + consistent with `Status`; M2 clears the unreachable rows first |
| Pause fields | none | `PausedAt`, `AccumulatedPausedSeconds` | unchanged | timers derive from stored values, survive restart; a pause-interval table is overkill |
| Stats columns | none | 4 `Stats*` | dropped **[Claude call]** | derivable, would drift or duplicate, shown nowhere that is not already derived |
| Entry status | Pending..Cancelled, ints 0-4 | rename, ints kept | unchanged | no data change |
| Unique entry index | (`EventId`,`PersonId`) WHERE Status <> 4 | WHERE Status IN (0,1) | unchanged | the existing one blocks Done + next round |
| Round | none | `Round` | `Round` + unique (`EventId`,`PersonId`,`Round`) **[Claude call]** | the DB guards "strictly increasing per person" cheaply |
| Position | int | contiguous among Waiting | unchanged; non-unique index | a unique position index breaks swaps inside one save |
| Indexes `EventPosition`, `EventStatus` | both exist | one (`EventId`,`Status`,`Position`) | one replaces both | the new one covers both prefixes; fewer writes |
| `IsReady` | none | bool | unchanged | needed by undo and promotion in Services |
| Duration | `PerformanceDurationMinutes` | seconds column replaces it | unchanged | minutes is too coarse for a 4 minute song |
| Name unique index | unique incl. start time | plain index + service check | keep unique **[Claude call]** + service per-date rule | free DB backstop in collation; the service is the stricter rule |
| Venue FK | Cascade | not addressed | Restrict **[Claude call]** | cascade would delete history if the guard were bypassed |
| `Venue.Events` | legacy type; feeds `EventCount` and the delete guard | not addressed (T-020 would break the build and the guard) | repointed **[Claude call]** | the only live consumer of the legacy type |
| Person FK on entries | Restrict | unchanged | Restrict + delete guard in `PersonService` **[Claude call]** | today `DeletePersonsAsync` has no guard; a singer with entries would fail with a constraint error |
| Song FK on entries | SetNull | unchanged | unchanged | SetNull only nulls a pointer, the entry is kept; the history shows "No song" (accepted) |
| Event FK on entries | Cascade | unchanged | Restrict **[Claude call]** (Helder: no cascade over event data) | deleting an event with entries must fail at the database; the service allows delete only for Created + zero entries (REQ-QUEUE-04, 56) |
| Event deletion | not addressed | any Created or Finished event, entries deleted with it | only Created with zero entries **[Claude call]** | performance history is never deleted |
| `People.Participations`/`Absences` | stored counters, no writer | not addressed | not maintained; derived from entries; column drop is a separate follow-up | the DTO, service, 3 tests and 1 raw INSERT test still use them; touching the person feature needs its own change item |
| `QueueActive` | bool | not addressed | not carried | derived from `Status` |
| `EventParticipations` | Present/Absent + Timestamp | dropped | dropped | Done and Absent entries carry the same facts, per performance |
| Video choice | `SongKaraokeUrls` (many per song) | "the song's video" | rule: `LastUsedAt` desc, `PlayCount` desc, `AddedAt` desc; read only (REQ-QUEUE-54) | one deterministic pick; queue writes no catalog counters |
| `Catalog` | performers per song | not addressed | unchanged; artist search in the song picker matches original artist or any `Catalog` performer | covers the performer-name searches |

### (c) What is absorbed from legacy

- Venue FK `Restrict` (events are history).
- The `Venue.Events` navigation (list count, delete guard), repointed.
- Per-person attendance outcome (Present/Absent) and its timestamp: now Done / Absent on `QueueEntries`, with `PerformanceEndTime` or `ModifiedAt`; finer, one row per performance.
- The calendar date of an event: `ScheduledStartTime`, and the service rule that names are unique per venue and date.
- "Is the queue active": `Status` Started or Paused.
- Person participation and absence totals: preserved as derived counts (REQ-QUEUE-55).

### (d) What is dropped and the history consequence

- `Events`, `EventParticipations` tables (M1): consequence none; no code wrote them. Their dev rows, if any, are lost (disposable).
- `QueueActive`, `EventDate`, `EventName`: replaced by the fields above.
- `QueueEntries.PerformanceDurationMinutes` (M2): none, nothing writes it today.
- `Stats*` (draft only, never created): none.
- `People.Participations`/`Absences`: stay (unused) until a person-feature change; they are NOT history, the entries are.
- Events with any performance activity can no longer be deleted (REQ-QUEUE-04, rule from Helder, 2026-12-18): a Finished event and its entries are kept for good, and no cascade can remove them. History loss through event delete: none.
- Deleting a song nulls `QueueEntries.SongId`: the sung title is lost for those entries.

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
// NOTE (2026-12-21, Rebuild Test): the shipped QueueEntryView also carries PausedSeconds and DisplayPosition (code holds the order).
// QueueSnapshot carries no event name, mode or PausedAt: the live screen reads the name once through IEventService.GetAsync.

public interface IEventService
{
    Task<(bool success, string message, Event? entity)> CreateAsync(EventInput input, CancellationToken ct = default);
    Task<(bool success, string message, Event? entity)> UpdateAsync(int eventId, EventInput input, CancellationToken ct = default);
    Task<(bool success, string message)> DeleteAsync(int eventId, CancellationToken ct = default);   // REQ-04, 04a, 04b, 04c: refuses unless Created with zero entries
    Task<(bool success, string message, Event? entity)> StartAsync(int eventId, CancellationToken ct = default);   // REQ-06, 06a
    Task<(bool success, string message, Event? entity)> PauseAsync(int eventId, CancellationToken ct = default);   // REQ-07
    Task<(bool success, string message, Event? entity)> ResumeAsync(int eventId, CancellationToken ct = default);  // REQ-08
    Task<(bool success, string message, Event? entity)> FinishAsync(int eventId, CancellationToken ct = default);  // REQ-09 ("End event")
    Task<(bool success, string message, Event? entity)> GetAsync(int eventId, CancellationToken ct = default);
    Task<(IReadOnlyList<EventListItemDto> items, int totalCount)> GetPagedForListAsync(int page, int pageSize, string? searchTerm, CancellationToken ct = default);  // REQ-01, 04d: newest scheduled start first; items carry EntryCount; delegates to IEventRepository (T-030)
}
public sealed record EventInput(string Name, int VenueId, DateTime ScheduledStart, DateTime ScheduledEnd, QueueMode Mode);

public interface IQueueService
{
    Task<(bool success, string message, QueueEntry? entity)> AddSingerAsync(int eventId, int personId, CancellationToken ct = default);          // REQ-26, 27a, 19a
    Task<(bool success, string message, QueueEntry? entity)> AddNewSingerAsync(int eventId, string name, CancellationToken ct = default);        // REQ-27 (uses IPersonService.CreatePersonAsync)
    Task<(bool success, string message, PromotionResult? result)> PromoteNextAsync(int eventId, CancellationToken ct = default);                  // REQ-28, 30, 41
    Task<(bool success, string message, PromotionResult? result)> FinishSingerAsync(int entryId, CancellationToken ct = default);                 // REQ-18, 28
    Task<(bool success, string message, PromotionResult? result)> MarkAbsentAsync(int entryId, CancellationToken ct = default);                   // REQ-21, 42
    Task<(bool success, string message, PromotionResult? result)> MoveToEndOfNext3Async(int entryId, bool extendsPrevious = false, CancellationToken ct = default);   // REQ-30, 30b, 38a. [Claude call] explicit flag: the UI passes true when the Ready-check sheet was opened by a Finish (that move joins the Finish undo unit); false otherwise
    Task<(bool success, string message, PromotionResult? result)> StartNotReadyAsync(int entryId, bool extendsPrevious = false, CancellationToken ct = default);   // REQ-30c, 38b. Marks Ready and promotes in one transaction; false clears the undo target, true keeps it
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

`PromotionResult` branching: `FinishSingerAsync`/`MarkAbsentAsync`/`PromoteNextAsync` return `Promoted` (entry now Singing), `NeedsReadyDecision` (Next 1 not Ready; `CandidateEntryId` set; UI opens the Ready-check sheet), `NothingToPromote` (empty stage) or `Blocked` (Paused or not Started, `Message` set). The UI never decides; it renders the outcome. Returned tuples: Blocked -> `(true, "Resume the event first" | "Start the event first")`; NothingToPromote, NothingToMove, NeedsReadyDecision, Promoted -> `(true, "")`; someone already singing, entry not found or not Waiting, Finish on a non-Singing entry -> `(false, <message>)`, no outcome. The UI shows any non-empty message in the feedback line. `PromoteNextAsync` calls `IQueueUndoService.Clear` (REQ-QUEUE-38); on End event the live screen calls `Clear` after `FinishAsync` succeeds (REQ-QUEUE-40). On the performance view a `NeedsReadyDecision` returns to the live screen, which opens the Ready-check sheet (REQ-QUEUE-17c). After the admin chooses "Move to end of Next 3", the UI calls `MoveToEndOfNext3Async(entryId)`, which moves and re-evaluates and returns the next `PromotionResult`; the sheet is shown again if needed. When Next 1 is the only Waiting entry and not Ready, `MoveToEndOfNext3Async` moves nothing and returns `PromotionOutcome.NothingToMove` (REQ-QUEUE-30b); the Service also returns `NeedsReadyDecision` with a changed `CandidateEntryId` only when a different entry became Next 1, so the loop-avoidance rule lives in the Service and the UI only renders the outcome (NothingToMove: close the sheet and show "Tick Ready or add another singer" in the feedback line). `kind` tells Undo how to revert: Finish restores the Done entry to Singing and deletes the appended next-round entry (listed in `createdEntryIds`); Absent of the Singing entry restores Singing and any promoted entry to Waiting; Add deletes the entries in `createdEntryIds` and closes the gaps; Move and Remove restore `before`. `extendsPrevious` makes Finish plus the following move one undo unit (REQ-QUEUE-38a). **[Claude call]** The flag reaches `Capture` through an explicit `bool extendsPrevious` parameter of `MoveToEndOfNext3Async` (default `false`); the service never infers it from timing or history. The UI passes `true` only when the Ready-check sheet was opened by the `NeedsReadyDecision` of a `FinishSingerAsync` call. `StartNotReadyAsync` has the same kind of flag, `true` when the sheet was opened by a Finish or by an Absent of the Singing entry (REQ-QUEUE-38b); so the sheet remembers which of the three actions opened it (main button, Finish, Absent), also when it comes from the performance view.

`IQueueEstimateService` is a pure function: `GetSnapshotAsync` loads the data, builds an `EstimateInput` and calls it. "Frozen while Paused" (REQ-QUEUE-23) is computed from the stored paused seconds and `PausedAt`: while Paused the estimate substitutes `PausedAt` for `now` (the open pause is `now - PausedAt`), so the displayed completion time is constant while Paused and shifts later by exactly the paused duration on resume.

`MarkAbsentAsync` on a Waiting entry marks it Absent and returns `PromotionOutcome.NothingToPromote` (no promotion); on the Singing entry it follows the promotion rules (REQ-QUEUE-21, 28, 42). `PerformancePausedSeconds` is written on resume (closed pause added to the Singing entry) and on finish (open pause closed first). Ending an event with someone Singing marks that entry Done and appends no next-round entry; an open pause is folded into `AccumulatedPausedSeconds` (and the entry's paused seconds) and `PausedAt` is cleared; Waiting entries stay Waiting; no stats are stored (REQ-QUEUE-09, 11).

`IQueueUndoService` is Singleton but depends on scoped repositories: it creates a scope per call through `IServiceScopeFactory` and resolves them inside it, so it holds no captive scoped dependency. Undoing an Add deletes the entry and closes the position gaps (REQ-QUEUE-39).

## DI registration (services and repositories in `MyVocaList/Extensions/ServiceCollectionExtensions.cs` by T-040; pages and ViewModels in `MyVocaList/MauiProgram.cs` by the UI tasks)

| Type | Lifetime | Reason |
|------|----------|--------|
| `IEventRepository`, `IQueueEntryRepository` | Scoped | repositories |
| `IEventService`, `IQueueService`, `IQueueEstimateService` | Scoped | services (registered in T-040, Phase 3b, in `ServiceCollectionExtensions.cs`, e.g. next to `services.AddScoped<IVenueService, VenueService>()`) |
| `IQueueUndoService` | **Singleton** | holds the in-memory undo target across scopes; cleared on restart (REQ-QUEUE-39b); creates a scope per call via `IServiceScopeFactory` (no captive dependency) |
| `QueuePage`, `EventFormPage`, `QueueLivePage`, `QueuePerformancePage` and their ViewModels | Transient | pages; the page task registers its page and ViewModel in `MauiProgram.cs` (T-041b, T-042b, T-045c, T-053b; the sheet ViewModels by T-055). `MauiProgram.cs` is sequential-only: those tasks never run in parallel with each other. Route constants: T-054a; `Routing.RegisterRoute` and the `NavigationConfig` entry: T-054b |

## Page structure

### QueuePage (events list)
`CrudListViewModelBase`, shimmer flag, MD3 FAB to `EventFormPage`, tap row -> `QueueLivePage`; row menu: Edit (offered ONLY while the event is Created, REQ-QUEUE-02a), Delete (enabled ONLY for a Created event with zero entries, otherwise disabled, REQ-QUEUE-04d; `SfBottomSheet` confirmation).

### EventFormPage
`SafeAreaEdges="All"` (text input). Fields: name (text), venue (existing venue picker pattern), scheduled start/end (Syncfusion date/time pickers), mode (`SfSegmentedControl` or radio, two options). Inline validation messages per `requirements.md § Validation rules`. Save is a filled button.

### QueueLivePage (stage screen), top to bottom
`SafeAreaEdges="Container"`.
1. **Top app bar:** event name, overflow menu with Pause / Resume / End event (REQ-QUEUE-17b). Resume is also the main action while Paused (REQ-QUEUE-41).
2. **Header:** status chip, elapsed, Estimated completion, round, Waiting / Done / Absent counts.
3. **Now Singing card** (adapted `CurrentSingerCard`): singer, song, timer; Finish, Absent, Change song as `SfButton`s. Tap body opens `QueuePerformancePage`.
4. **Up Next** (`SfListView`): positions 1 to 3 highlighted with badge; "Ready" `SfCheckBox` on Next 1; swipe (`SfListView` swipe templates) for Absent / Move to end; reorder per T-001 (drag, or per-row Move up / Move down / Move to end).
   As built (decision Helder, 2026-12-20): Up Next and Later are ONE `SfListView` over all Waiting rows (first 3 styled as Next 3, a "Later" divider before the rest) so a row can be dragged across the boundary (REQ-QUEUE-32); there is no Later expander.
5. **Expandable sections** (Syncfusion Toolkit expander, or `SfListView` groups if T-002 finds the expander unavailable): Done, Absent.
6. **Feedback line:** inline text for transient messages (REQ-QUEUE-47).
7. **Bottom app bar (MD3):** page-context actions only as icon buttons on the leading side (Undo, Add singer); the main action (Start event / Start singer / Next singer / Finish / Resume) is an extended FAB (>= 56 dp) on the trailing side of the same bar, built on the Toolkit `SfButton` with a local style (Helder, 2027-01-02; it was a hand-made `Border`). `SfButton` cannot tint an `ImageSource`, so icon and label go in its `Content` template, as in `VenueFormPage.xaml`. The ViewModel gives the icon for each label (REQ-QUEUE-41). Pause / Resume / End event stay in the top app bar menu. While Paused, Finish and Absent of the Now Singing entry are disabled (REQ-QUEUE-07a); Change song stays enabled. (Decided 2026-12-21.)

Screen awake while Started (REQ-QUEUE-43).

### QueuePerformancePage
Large Finish / Absent / Change song `SfButton`s, timer. Mechanical Karaoke: video host navigating to `YouTubePlayerPage` (`Routes.YouTubePlayer`, query `v`) when the song has a video id (opened on demand by an "Open video" action, not automatically; decision Helder, 2026-12-20); Bandokê: song title/artist and a lyrics area, no video panel (REQ-QUEUE-17, 17a).

### Sheets (`SfBottomSheet`)
Add-singer (text field + match list + "Add <name>"), song picker (search + list + "No song"), Ready-check (names the singer; "Start <name> now" / "Move to 3rd" / "Cancel", REQ-QUEUE-30; the name is read after the refresh, because a singer who just finished can be the next one), confirmations (delete event, offered only for a deletable event; end event).

### Delete-event flow
Row menu shows Delete only when the list item says the event is deletable (Status Created and `EntryCount` = 0; the events list query projects `EntryCount`). The row menu is the shared CRUD overflow button and sheet (`ListItemOverflowButton`, `CrudListView`), the same pattern as the other CRUD lists; the confirmation is the shared delete confirm sheet, not a dedicated one (`CrudListView` is a governed component; decision Helder, 2026-12-20). Tap -> confirmation `SfBottomSheet` -> `IEventService.DeleteAsync`. The service re-checks (status, then entry count through `IQueueEntryRepository`) and returns a failure tuple with the message of REQ-QUEUE-04a / 04b / 04c if refused; the UI shows that message in the feedback line and reloads the list. No cascade exists, so a bypassed check still fails at the database (Restrict).

## Interaction flows

- **Finish:** tap Finish -> `FinishSingerAsync` marks Done, appends Waiting (round+1), captures undo -> result: `Promoted` -> timer shows; `NeedsReadyDecision` -> Ready-check sheet; "Move to end of Next 3" -> `MoveToEndOfNext3Async(entryId, extendsPrevious: true)` (same undo unit; the sheet remembers it was opened by a Finish); "Start <name> now" -> `StartNotReadyAsync(entryId, extendsPrevious: true)`; dismiss -> no change (REQ-QUEUE-30a); `NothingToPromote` -> empty stage; `Blocked` -> message.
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
- Round of a person's entries is strictly increasing in creation order and unique per (event, person) (REQ-QUEUE-53).
- A venue with queue events and a person with queue entries cannot be deleted (REQ-QUEUE-51, 52); an event is deletable only when Created with zero entries (REQ-QUEUE-04); no relationship touching events or entries cascades (REQ-QUEUE-56).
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
**Chosen approach:** the newer entities are already mapped; M1 removes the legacy type, repoints `Venue.Events` and drops the legacy tables; good legacy ideas are absorbed (see Data storage review).
**Alternatives considered:** keep legacy (it lacks queue concepts); migrate data (data is disposable); store stats and person counters (derivable, would drift) **[Claude call]**.
**Reversibility:** Reversible with effort.
**Rationale:** Helder's decision, 2026-12-17.

### Decision: No cascade over event data; delete only an untouched event
**Chosen approach:** every FK touching `QueueManagementEvents` / `QueueEntries` is Restrict (Event->Venue, Entry->Event, Entry->Person); Entry->Song stays SetNull (nulls a pointer only). An event is deletable only when Created with zero entries (REQ-QUEUE-04, 56).
**Alternatives considered:** keep Cascade on Entry->Event with a service guard (rejected: a bypassed guard would silently delete history).
**Reversibility:** Reversible with effort (migration).
**Rationale:** Helder's rule, 2026-12-18 **[Claude call]** on the exact "deletable" condition.

**Out of scope:** the cascade behavior of every other relationship (Artist, Catalog, `SongKaraokeUrls`) is NOT changed here. The infra-wide switch is tracked as a separate backlog item, "Replace cascade delete across the infra layer with a less destructive behavior" (to be registered; id not yet assigned). Other delete operations are not addressed by this feature.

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
