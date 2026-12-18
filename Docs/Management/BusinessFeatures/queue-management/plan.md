# Queue Management Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: use `superpowers:subagent-driven-development` (recommended) or `superpowers:executing-plans` to implement this plan task by task. Steps use checkbox (`- [ ]`) syntax for tracking. Task ids match `tasks.md` 1:1 (T-001..T-060, with lettered sub-tasks such as T-010a/T-010b and the added T-054a/T-054b/T-055); tick the box in `tasks.md` (orchestrator only, sequential-only file) when a task is committed.

**Goal:** Ship the live karaoke queue: an events CRUD list (`QueuePage`), an event form, and a one-handed live "stage" screen with rounds, Ready-check, reorder, undo, estimate and a performance view, for Mechanical Karaoke and Bandoke.

**Architecture:** DRY Onion, Domain -> Infra -> Services -> UI. All business rules (promotion, rounds, estimate, undo, Ready-check branching) live in Services and return `(bool success, string message, T? entity)` tuples or a `PromotionResult`; ViewModels and pages only call and render. Each round is a new `QueueEntry` row (history kept); `IQueueUndoService` keeps one in-memory undo unit per event.

**Tech Stack:** .NET MAUI (net10.0-android / net10.0-ios), C#, CommunityToolkit.Mvvm, EF Core + SQLite, Syncfusion MAUI (versions from the `.csproj`, never from this file), xUnit + Moq (services), real temp-file SQLite (repositories, migrations).

**Spec:** `Docs/Management/BusinessFeatures/queue-management/requirements.md` (REQ-QUEUE-01..56) · `design.md` · `tasks.md` · UI prototype `prototype/`.

---

## Global Constraints

Verbatim from the spec and `CLAUDE.md`; every task and every subagent brief inherits them.

- Business logic in Services only (`[Unamendable]`); ViewModels and pages call a service and render the result (REQ-QUEUE-48).
- Never `DisplayAlert` / `DisplayActionSheet` / `DisplayPromptAsync`; every confirmation and picker is an `SfBottomSheet` (REQ-QUEUE-46).
- UI Component Priority: Syncfusion first (Toolkit, then the Community suite); stock MAUI only when Syncfusion has none. No DevExpress.
- Every `ContentPage` declares `SafeAreaEdges="Container"`, or `"All"` on pages with text input (EventFormPage) (REQ-QUEUE-49).
- English only: code, comments, logs, UI text.
- XAML: edit ONE file, build, fix, next. Never batch.
- Service return pattern: tuples `(bool success, string message, T? entity)`; never throw for expected business failures. Messages are exactly those in the spec ("Already in the queue", "Resume the event first", "Another event is running. End it first.", "End the event before deleting it", "A finished event keeps its history and cannot be deleted", "This event has queue activity and cannot be deleted", "Only a Created event can be edited", "This event is finished", "<name> has queue history and cannot be deleted").
- No C#-side string normalization for search or dedup (`ToLowerInvariant`, `RemoveDiacritics`, shadow columns forbidden); use `.UseCollation(CollationConstants.Default)` + `EF.Functions.Collate(...)`.
- No foreign key touching `QueueManagementEvents` or `QueueEntries` cascades: `QueueEntries->Events`, `Events->Venues`, `QueueEntries->People` are all `Restrict`; `QueueEntries->Songs` stays `SetNull` (REQ-QUEUE-56). Entries are never deleted except by Undo of an Add (REQ-QUEUE-55).
- Enums: `QueueEntryStatus` Waiting=0, Singing=1, Done=2, Absent=3, Removed=4 (integers kept); `EventStatus` Created, Started, Paused, Finished; `QueueMode { MechanicalKaraoke, Bandoke }` stored as INTEGER.
- Lists load like Venues: `CrudListViewModelBase`, off the UI thread, shimmer flag. One `ReplaceRange` per `RunOnUiThread` block.
- Repository tests use real SQLite (`TestDbContextFactory`), never in-memory EF, never a mocked DbContext. Service tests use Moq. Never touch `Shell.Current` in ViewModel tests. Respect `MigrationsLock`.
- Repositories set `ModifiedAt` on every write. Data is disposable (no data migration beyond M2's DELETE).
- TDD per `testing.md` risk tiers: A full Red-Green-Refactor, B example + edge tests, C no mandatory test (log the decision). Builder never edits a test to make it pass; a wrong-looking test is `blocked: spec gap`, escalate to Helder.
- AC traceability: the first line of every test carries `// [AC] REQ-QUEUE-NN: <criterion>`; one test, one AC.
- Sequential-only files (single writer): `MauiProgram.cs`, `MyVocaList/Extensions/ServiceCollectionExtensions.cs`, `MyVocaList/Navigation/Routes.cs`, `MyVocaList/Navigation/NavigationConfig.cs`, `AppShell.xaml(.cs)`, `Infra/AppDbContext.cs`, `Infra/Migrations/*`, any `GlobalUsings.cs`, `Directory.Build.props`, `tasks.md`.
- Every `.cs`/`.xaml` edit happens in a worktree on a task branch, never on `develop`/`main`. Max 4 parallel subagents per wave; one writer per file. Commit after every task (`/sln-commit`; `feat:` commits carry `Item: <backlog-id>`).
- Every created/moved/deleted `Docs/` file is registered in `MyVocaList.sln` in the same commit (blocking).
- Syncfusion API usage: Context7 against the exact `.csproj` version before coding (`/syncfusion/maui-toolkit` for the Toolkit, `sf-maui-mcp` for the suite); skills `myvocalist-coding` and `maui-current-apis` before any implementation.

## Review Focus

Five failure modes the spec implies but its ACs do not pin down. Each gets a test in the owning task.

1. **Double-tap on Finish.** A second `FinishSingerAsync` on an already Done entry must not append a second next-round entry, and must not capture a second undo unit. Test in T-034: `FinishSingerAsync_CalledTwice_AppendsExactlyOneWaitingEntry` (second call returns `success == false`; the `(EventId, PersonId, Round)` unique index is the backstop, proven in T-022).
2. **A singer alone in the queue.** After Finish, the only Waiting entry is the finishing person's own new round, not Ready: result is `NeedsReadyDecision` with that entry as candidate; "Move to end of Next 3" must return `NothingToMove` and never loop (REQ-QUEUE-30b). Test in T-034: `FinishSingerAsync_OnlySingerInEvent_ReturnsNeedsReadyDecisionThenNothingToMove` (its second half is also pinned in T-033 by `MoveToEndOfNext3Async_SoleEntryOwnedByJustFinishedSinger_ReturnsNothingToMove`).
3. **Undo restoring over later non-undoable edits.** REQ-QUEUE-38 says Ready ticks and song changes do not replace the undo target, REQ-QUEUE-39 says Undo restores the "exact" prior state. Pinned behavior (spec gap: REQ-38/39 needs a ruling from Helder): Undo restores Position, Status, IsReady, Round and timestamps of the captured entries, but never overwrites a `SongId` set after the capture. Test in T-038: `UndoMove_AfterSongChangeOnMovedEntry_KeepsNewSong`. If Helder rules otherwise the test is the one to change (via a spec change first).
4. **Restart in the middle of a pause.** `PausedAt` and `AccumulatedPausedSeconds` are persisted; a fresh `GetSnapshotAsync` after reopening a Paused event (new service scope, same database) must return the same frozen `Elapsed` and the same `EstimatedCompletion` as before. Test in T-039: `GetSnapshotAsync_PausedEventReloadedInNewScope_ElapsedAndEstimateUnchanged`. Related: `now < ActualStartTime` (clock change) clamps elapsed to 0 and the estimate to `>= now` (T-037 `GetEstimate_NowBeforeSingingStart_ClampsToNow`).
5. **Round arithmetic with Removed, Absent and undone Add.** Re-adding a person whose latest entry is Removed, Absent or Done uses `max(round) + 1` over ALL their entries in the event (REQ-QUEUE-19a); Undo of an Add deletes the row so the next add reuses that round without violating `(EventId, PersonId, Round)`. Tests in T-032: `AddSingerAsync_PersonWithRemovedRound2_GetsRound3`, `AddSingerAsync_AfterUndoOfAdd_ReusesRound` (the second needs T-038's delete, so it lives in T-038 as `UndoAdd_ThenAddSamePerson_RoundReused`).

---

## Wave map

DRY Onion order, sequential-only files serialized, max 4 parallel. "Stream" = one subagent in its own worktree; a wave ends only when every stream has committed. Lettered tasks (T-010a, T-010b...) are sub-tasks of one original task, each at most 5 files.

| Wave | Tasks | Parallel streams | Notes |
|------|-------|------------------|-------|
| W0 | T-001, T-002 | 2 | Spikes. T-001 is throwaway code in a spike worktree; only `findings.md` is kept. Failure of drag AND the fallback escalates to Helder. |
| W1 | T-010a, T-010b | 2 | Domain. Disjoint files. |
| W2 | T-010c, T-011 | 2 | T-010c needs `UndoActionKind` (T-010b); T-011 needs `QueueMode` and the renamed status (T-010a) and shares `QueueEntryConfiguration.cs` with T-010a, so it runs after it. |
| W3 | stream A: T-020a -> T-020b -> T-020c -> T-021 -> T-022 (strictly sequential: `AppDbContext.cs`, `Migrations/*`); stream B: T-037 | 2 | T-037 is a pure function with no DB, depends only on T-010b and T-010c. |
| W4 | T-023a, T-023b `[P]`, then T-024 | 2 then 1 | T-024 needs `IQueueEntryRepository.AnyForPersonAsync` (T-023b). T-024 touches `PersonService.cs` only after its `changes/` item exists (its Step 1). |
| W5 | stream A: T-030 -> T-031 (`EventService.cs`); stream B: T-032 -> T-033 -> T-034 -> T-035 -> T-036 (`QueueService.cs` and its partials, one writer at a time) | 2 | `IQueueUndoService` (interface only) is created in T-010c so T-033..T-035 can call `Capture`; real implementation in T-038. |
| W6 | T-038 -> T-039 | 1 | After both W5 streams. |
| W7 | T-040 -> T-054a | 1 | Sequential-only registration and route constants. |
| W8 | T-041a, T-044, T-042a, T-045a | 4 | None touches a sequential-only file except T-045a (`ServiceCollectionExtensions.cs`, which nothing else in this wave touches). |
| W9 | T-041b, T-045b | 2 | T-041b registers in `MauiProgram.cs`; T-045b does not. |
| W10 | T-045c | 1 | Needs T-044, T-045b, T-001, T-002, T-054a. Registers in `MauiProgram.cs`; first consumer of `CurrentSingerCard`. |
| W11 | T-046, T-042b | 2 | T-042b registers in `MauiProgram.cs`; T-046 does not. |
| W12 | stream A: T-047a; stream B: T-050a; stream C: T-050b; stream D: T-053a -> T-053b | 4 | T-047a is not dispatchable until T-001 is committed. T-053b registers in `MauiProgram.cs` (nothing else in this wave does). |
| W13 | T-048, T-049 | 2 | Sheet, ViewModel and tests only; no page file. They follow T-047a; their hook-up into the page is T-047b (W14), which needs their types. |
| W14 | stream A: T-055 -> T-047b -> T-051 -> T-052 | 1 | One stream: T-055 owns `MauiProgram.cs` (sheet ViewModels); T-047b, T-051, T-052 are the writers of `QueueLivePage.xaml(.cs)` in turn. |
| W15 | T-054b | 1 | Sequential-only: `AppShell.xaml.cs`, `NavigationConfig.cs`; needs every page type. |
| W16 | T-060 | 1 | Verification. |

Why T-054 is split: the route constants (T-054a) are needed by T-041a before any page exists; `Routing.RegisterRoute(..., typeof(Page))` and the `NavigationConfig` entry need the page types, so they wait for the pages (T-054b).

Why the hook-ups are T-047b and not part of T-048/T-049: `QueueLivePage.xaml(.cs)` and the `QueueLiveViewModel` partials have one owner per task. T-047 owns the hook-ups for both sheets; to compile, T-047b needs the sheet types from T-048/T-049. No task merges a hook-up on another task's behalf.

Note: there is no `QueuePage` / `EventFormPage` / `QueueLivePage` / `QueuePerformancePage` today (checked with `git ls-files`); every UI file below is new. Service and repository registrations live in `MyVocaList/Extensions/ServiceCollectionExtensions.cs` (e.g. `services.AddScoped<IVenueService, VenueService>()` at line 130), pages and ViewModels in `MyVocaList/MauiProgram.cs` (e.g. `AddTransient<VenuesPage>()`). Migrations use `dotnet ef migrations add <Name> -p Infra -s Infra` (`.claude/library/database-setup.md`).

Standard verification at the end of every task (omitted from each task below): `dotnet build MyVocaList.sln` (0 errors), the task's test filter (all pass), `dotnet test Tests/MyVocaList.Tests.csproj` before the wave closes, then `/sln-commit`. "Passed: N" counts every `[Theory]` case as one test.

Every task carries `Review lane:` (Standard unless stated; Elevated: T-020a..c, T-022, T-024, T-038, T-040; Architectural: T-010a..c, T-044, T-045a..c), `Consumes`, `Files owned` (the Files list) and a `Demo` or AC mapping line.

---

## Phase 0 — Spikes

### T-001 Spike: drag-reorder in `SfListView` `[P]`

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-32, 32a..32c (verdict only). **Files owned:** `Docs/Management/BusinessFeatures/queue-management/findings.md` (register in `MyVocaList.sln`); a throwaway page in the spike worktree only (never merged).
**Consumes:** `Syncfusion.Maui.ListView.SfListView` (Context7 for the exact `.csproj` version: drag-and-drop reordering API, `ItemDragging`, Android long-press).
**Produces:** a `findings.md` verdict: PASS (drag works, order persists on drop, Singing/Done/Absent rows not draggable) or FAIL with the reason. Blocks T-045c and T-047a.

- [ ] Step 1: Check the Syncfusion docs (Context7) for `SfListView` item drag-and-drop and its version support; record the API names.
- [ ] Step 2: In a spike worktree build a page with 6 Waiting rows and 1 non-draggable header row; long-press, drag, drop; log the new order in the drop callback. Run on the Android emulator (`docs/DevEnv`, SDK in Program Files (x86)).
- [ ] Step 3: Verify: order changes visually, drop callback gives old and new index, a "pinned" row refuses to drag, scrolling still works.
- [ ] Step 4: Write `findings.md` (verdict, API used, gotchas). Verdict PASS -> REQ-QUEUE-32 applies; FAIL -> REQ-QUEUE-32a..32c apply. **If the drag fails, do NOT pick another drag library or a custom gesture: the fallback is exactly 32a..32c; if the fallback is also infeasible, stop and escalate to Helder.**
- [ ] Step 5: Commit `findings.md` only: `docs: queue-management T-001 drag-reorder spike findings`.

### T-002 Spike: Toolkit snackbar, expander, segmented control `[P]`

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-47, 13, 14 (findings only). **Files owned:** `Docs/Management/BusinessFeatures/queue-management/findings.md` (same file as T-001: run T-002 and T-001 in separate worktrees and merge the two sections by hand, or let T-002 write first).
**Consumes:** Context7 `/syncfusion/maui-toolkit`.
**Produces:** table in `findings.md`: snackbar (yes/no), expander control name, segmented control name, each with the Context7 source.

- [ ] Step 1: Query Context7 `/syncfusion/maui-toolkit` for Snackbar, Expander, SegmentedControl, BottomSheet; note exact type names and namespaces.
- [ ] Step 2: Write the findings (REQ-QUEUE-47: snackbar replaces the inline feedback line only if it exists; REQ-QUEUE-13/14: Toolkit expander, else `SfListView` groups).
- [ ] Step 3: Commit: `docs: queue-management T-002 toolkit control findings`.

---

## Phase 1 — Domain

### T-010a `QueueMode` and `QueueEntryStatus` rename (Level C)

**Review lane:** Architectural. **Demo/AC:** REQ-QUEUE-50 (enum), REQ-QUEUE-33 (kept integers); existing `NextSingerAlertServiceTests` stay green.
**Files owned (5):**
- Create `Contracts/Enums/QueueMode.cs`
- Modify `Contracts/Enums/QueueEntryStatus.cs` (rename members)
- Modify the three known references (confirm the full list with `Grep "QueueEntryStatus\.(Pending|Performing|Completed|Cancelled)"` before editing; if it is larger than these three, split the extra files into a new lettered task before dispatch): `Infra/EntityEFConfig/QueueEntryConfiguration.cs`, `Services/NextSingerAlertService.cs`, `Tests/Unit/Services/NextSingerAlertServiceTests.cs`

**Consumes:** nothing. **Produces:**
```csharp
public enum QueueMode { MechanicalKaraoke, Bandoke }
public enum QueueEntryStatus { Waiting = 0, Singing = 1, Done = 2, Absent = 3, Removed = 4 }  // was Pending, Performing, Completed, Absent, Cancelled
```
Two types named `Event` coexist (legacy `Domain/Entity`, new `Domain/Entities`) until T-020b; qualify the namespace meanwhile.

- [ ] Step 1: Create `QueueMode`, rename the four `QueueEntryStatus` members keeping 0..4; fix all references.
- [ ] Step 2: `dotnet build MyVocaList.sln` -> `Build succeeded. 0 Error(s)`; `dotnet test Tests/MyVocaList.Tests.csproj --filter "FullyQualifiedName~NextSingerAlertServiceTests"` -> `Passed!`.
- [ ] Step 3: Log the no-test decision (Level C) in `task-log.md`; commit `feat: queue mode enum and entry status rename` (trailer `Item:`).

### T-010b Result and input records (Level C)

**Review lane:** Architectural. **Demo/AC:** REQ-QUEUE-30, 06..10, 50 (types only; behavior tested in T-031, T-033, T-037).
**Files owned (4):** Create `Domain/ReadModels/PromotionResult.cs` (also holds `PromotionOutcome`), `UndoActionKind.cs`, `EventInput.cs`, `EstimateInput.cs`.
**Consumes:** `QueueMode` (T-010a), existing `EventStatus`.
**Produces (exact):**
```csharp
public enum PromotionOutcome { Promoted, NeedsReadyDecision, NothingToPromote, NothingToMove, Blocked }
public sealed record PromotionResult(PromotionOutcome Outcome, int? PromotedEntryId, int? CandidateEntryId, string? Message);
public enum UndoActionKind { Finish, Absent, Move, Remove, Add }
public sealed record EventInput(string Name, int VenueId, DateTime ScheduledStart, DateTime ScheduledEnd, QueueMode Mode);
public sealed record EstimateInput(EventStatus Status, DateTime? PausedAt, int WaitingCount, bool IsSinging,
    DateTime? SingingStart, int SingingPausedSeconds, IReadOnlyList<int> DoneDurationSeconds);
```

- [ ] Step 1: Add the four files with the exact signatures above. Step 2: `dotnet build MyVocaList.sln` -> 0 errors. Step 3: log the no-test decision; commit `feat: queue result and input records`.

### T-010c Read-model records and service interfaces (Level C)

**Review lane:** Architectural. **Demo/AC:** REQ-QUEUE-11, 13, 14, 19, 37..40 (types only).
**Files owned (4):** Create `Domain/ReadModels/QueueSnapshot.cs`, `QueueEntryView.cs`; `Domain/ServicesInterfaces/IQueueUndoService.cs`, `IQueueEstimateService.cs` (interfaces only; implemented in T-037/T-038).
**Consumes:** `UndoActionKind`, `EstimateInput` (T-010b), existing `EventStatus`, `QueueEntry` (`Domain/Entities`). Use `MyVocaList.Domain.Entities.Event` fully qualified wherever `Event` is named while the legacy type exists.
**Produces (exact):**
```csharp
public sealed record QueueSnapshot(
    int EventId, EventStatus Status, int Round, QueueEntryView? NowSinging,
    IReadOnlyList<QueueEntryView> Waiting, IReadOnlyList<QueueEntryView> Done, IReadOnlyList<QueueEntryView> Absent,
    int WaitingCount, int DoneCount, int AbsentCount, TimeSpan Elapsed, DateTime? EstimatedCompletion, bool CanUndo);
public sealed record QueueEntryView(int EntryId, int PersonId, string PersonName, int Round, int Position,
    bool IsReady, int? SongId, string? SongTitle, string? ArtistName, DateTime? PerformanceStartTime, TimeSpan? Duration);
public interface IQueueEstimateService
{
    DateTime? GetEstimate(EstimateInput input, DateTime now);   // null => placeholder
}
public interface IQueueUndoService
{
    void Capture(int eventId, UndoActionKind kind, IReadOnlyList<QueueEntry> before,
                 IReadOnlyList<int>? createdEntryIds = null, bool extendsPrevious = false);
    bool CanUndo(int eventId);
    Task<(bool success, string message)> UndoAsync(int eventId, CancellationToken ct = default);
    void Clear(int eventId);
}
```

- [ ] Step 1: Add the four files. Step 2: `dotnet build MyVocaList.sln` -> 0 errors. Step 3: log the no-test decision; commit `feat: queue snapshot records and undo/estimate interfaces`.

### T-011 Entity changes (Level B)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-18, 19, 19a, 29, 33, 50, 09 (proven by T-022/T-023 tests). Depends on T-010a (needs `QueueMode`, the renamed status, and the shared `QueueEntryConfiguration.cs`).
**Files owned (4):** Modify `Domain/Entities/Event.cs`, `Domain/Entities/QueueEntry.cs`, `Infra/EntityEFConfig/QueueManagementEventConfiguration.cs`, `Infra/EntityEFConfig/QueueEntryConfiguration.cs` (compile fixes only; the real mapping is T-021).
**Consumes:** `QueueMode` (T-010a).
**Produces:** `Event.Mode : QueueMode`, `Event.PausedAt : DateTime?`, `Event.AccumulatedPausedSeconds : int`; `QueueEntry.Round : int = 1`, `IsReady : bool`, `PerformancePausedSeconds : int`, `PerformanceDurationSeconds : int?`; remove `PerformanceDurationMinutes`. No Stats fields.

- [ ] Step 1: Edit both entities (compile-level change; defaults `Round = 1`).
- [ ] Step 2: Fix compile errors in the two configurations minimally.
- [ ] Step 3: `dotnet build MyVocaList.sln` -> 0 errors. Entity behavior is proven by T-022/T-023 tests; log the decision.
- [ ] Step 4: Commit `feat: queue entity fields for rounds, ready and paused time`.

---

## Phase 2 — Infra (sequential-only: `AppDbContext.cs`, `Migrations/*`, single writer)

M1 is three tasks because retiring the legacy `Event` cannot be one 7-file commit. Each commit compiles: T-020a removes only the participation entity, T-020b removes the legacy `Event` and repoints `Venue`, T-020c adds the migration and the DB-level tests (red until the migration exists).

### T-020a M1 part 1: remove `EventParticipation` (Level B)

**Review lane:** Elevated. **Demo/AC:** REQ-QUEUE-05 (verified by T-020c's `LegacyTables_AreDropped`).
**Files owned (4):** Delete `Domain/Entity/EventParticipation.cs`, `Infra/EntityEFConfig/EventParticipationConfiguration.cs`; modify `Domain/Entity/Event.cs` (remove the `Participations` navigation, the only reference besides the two deleted files), `Infra/AppDbContext.cs` (remove `DbSet<EventParticipation> EventParticipations` and `ApplyConfiguration(new EventParticipationConfiguration())`). `Person.cs` has no `EventParticipation` navigation (checked with Grep).
**Consumes:** `MigrationsLock` (no migration yet).

- [ ] Step 1: Remove the four items above. Step 2: `dotnet build MyVocaList.sln` -> 0 errors; `--filter "FullyQualifiedName~VenueServiceTests"` -> `Passed!`. Step 3: commit `refactor: remove legacy EventParticipation entity` (no migration yet; T-020c generates it with the table drops).

### T-020b M1 part 2: retire legacy `Event`, repoint `Venue`, Restrict (Level B)

**Review lane:** Elevated. **Demo/AC:** REQ-QUEUE-05, 51, 56 (verified by T-020c).
**Files owned (5):** Delete `Domain/Entity/Event.cs`, `Infra/EntityEFConfig/EventConfiguration.cs`; modify `Domain/Entity/Venue.cs` (`Events` -> `ICollection<Domain.Entities.Event>`), `Infra/AppDbContext.cs` (remove `DbSet<Event> Events` and `ApplyConfiguration(new EventConfiguration())`), `Infra/EntityEFConfig/QueueManagementEventConfiguration.cs` (`HasOne(e => e.Venue).WithMany(v => v.Events).OnDelete(DeleteBehavior.Restrict)` **[Claude call]**, explicit: today Cascade by convention). `Infra/Repository/VenueRepository.cs` needs no edit: its `v.Events.Count()` projections (lines 108, 120, 132, 171) compile against the new type; confirm by build and the VenueRepository tests.

- [ ] Step 1: Apply the edits. Step 2: `dotnet build MyVocaList.sln` -> 0 errors. Step 3: commit `refactor: retire legacy Event and repoint Venue.Events (Restrict)`. The database-shape tests stay red until T-020c, so the full suite is not run here.

### T-020c M1 part 3: migration and DB-level guard tests (Level B)

**Review lane:** Elevated. **Demo/AC:** REQ-QUEUE-05, 51, 56.
**Files owned (4):** Create `Infra/Migrations/<ts>_RetireLegacyEventAndRestrictVenueFk.cs`, its `.Designer.cs`, update `AppDbContextModelSnapshot.cs` (all via `dotnet ef migrations add`); create `Tests/Integration/Repositories/VenueQueueEventGuardTests.cs`.
**Consumes:** `MigrationsLock`. **Produces:** one `Event` type; Venue delete is blocked by a queue event at service AND database level.

- [ ] Step 1: Write failing tests (real SQLite, `TestDbContextFactory`, database built with `Database.Migrate()`), each starting `// [AC] REQ-QUEUE-51:`:
  - `GetByIdsWithHasEventsAsync_VenueWithQueueEvent_ReturnsEventCountOne`
  - `VenueService_DeleteVenueWithQueueEvent_IsRejectedAndEventKept`
  - `DirectDeleteOfVenueRow_WithQueueEvent_ThrowsForeignKeyViolation_EventsIntact` (`ExecuteSqlRaw("DELETE FROM Venues WHERE Id = {0}")` throws `DbUpdateException`/`SqliteException` with `FOREIGN KEY`; event row count still 1). Add `[AC] REQ-QUEUE-56` for the FK part.
  - `LegacyTables_AreDropped` (`[AC] REQ-QUEUE-05`; `sqlite_master` has no `Events` / `EventParticipations`).
- [ ] Step 2: Run to fail: `dotnet test Tests/MyVocaList.Tests.csproj --filter "FullyQualifiedName~VenueQueueEventGuardTests"` -> FAIL (legacy tables and Cascade FK still in the database).
- [ ] Step 3: `dotnet ef migrations add RetireLegacyEventAndRestrictVenueFk -p Infra -s Infra` (`.claude/library/database-setup.md`); review the generated SQL (drops `Events`, `EventParticipations`, rebuilds `QueueManagementEvents` for the FK change).
- [ ] Step 4: Run to pass: same filter -> `Passed!  Passed: 4`; then `--filter "FullyQualifiedName~VenueServiceTests|FullyQualifiedName~VenueRepositoryTests"` -> `Passed!`.
- [ ] Step 5: Commit `feat: M1 migration drops legacy Event tables, Restrict the venue FK`.

### T-021 EF configuration (Level B)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-27a, 33, 50, 53, 56.
**Files owned (3):** Modify `Infra/EntityEFConfig/QueueEntryConfiguration.cs`, `Infra/EntityEFConfig/QueueManagementEventConfiguration.cs`; create `Tests/Integration/Repositories/QueueModelConfigurationTests.cs` (model-level assertions through `context.Model.FindEntityType(...)`).
**Consumes:** the T-020c model. **Produces:** the mapping of design.md `EF configuration`: `Mode` enum-to-int default `MechanicalKaraoke`; `EventId` FK Restrict; default Waiting; unique filtered (`EventId`,`PersonId`) WHERE `Status IN (0,1)`; unique (`EventId`,`PersonId`,`Round`); index (`EventId`,`Status`,`Position`) replacing `IX_QueueEntries_EventPosition` and `IX_QueueEntries_EventStatus`; `IX_QueueManagementEvents_UniqueName` kept.

- [ ] Step 1: Failing tests: `QueueEntry_EventFk_IsRestrict` (REQ-QUEUE-56), `QueueEntry_PersonFk_IsRestrict`, `QueueEntry_SongFk_IsSetNull`, `QueueEntry_HasUniqueIndexOnEventPersonRound` (REQ-QUEUE-53), `QueueEntry_ActiveUniqueIndex_FilterCoversWaitingAndSinging` (REQ-QUEUE-27a), `Event_Mode_IsStoredAsInteger_DefaultMechanical` (REQ-QUEUE-50).
- [ ] Step 2: Run to fail: `--filter "FullyQualifiedName~QueueModelConfigurationTests"` -> FAIL.
- [ ] Step 3: Implement the configuration changes (no migration yet; T-022 generates it).
- [ ] Step 4: Run to pass -> `Passed!  Passed: 6`. Commit `feat: queue EF configuration (Restrict FKs, round index, enum mode)`.

### T-022 M2 migration and DB-level guards (Level B)

**Review lane:** Elevated. **Demo/AC:** REQ-QUEUE-33, 50, 53, 56, 52, 18.
**Files owned (4):** Create `Infra/Migrations/<ts>_QueueRoundsReadyAndRestrictEntries.cs` (+ Designer, snapshot update; hand-edit: `DELETE FROM QueueEntries; DELETE FROM QueueManagementEvents;` FIRST in `Up`); create `Tests/Integration/Migrations/QueueManagementMigrationTests.cs` (precedent `PersonBirthDayMonthMigrationTests`).
**Consumes:** `MigrationsLock`, the T-021 configuration.

- [ ] Step 1: Failing tests (real SQLite; migrate to the previous migration, insert an old-shape row incl. `Mode='VideoKaraoke'`, then migrate up):
  - `M2_Up_OnDatabaseWithOldShapeRow_Applies` (REQ-QUEUE-50)
  - `M2_Up_AddsColumns_AndDropsPerformanceDurationMinutes` (REQ-QUEUE-33)
  - `DuplicatePersonEventRound_IsRejected_ByUniqueIndex` (REQ-QUEUE-53)
  - `DirectDeleteOfEventWithEntries_Fails_RowsIntact` (REQ-QUEUE-56)
  - `DirectDeleteOfPersonWithEntries_Fails_RowsIntact` (REQ-QUEUE-52)
  - `DoneAndNextRoundWaiting_ForSamePerson_Coexist` (REQ-QUEUE-18 storage side; proves the old `[Status] <> 4` index is gone)
- [ ] Step 2: Run to fail: `--filter "FullyQualifiedName~QueueManagementMigrationTests"` -> FAIL (migration missing).
- [ ] Step 3: `dotnet ef migrations add QueueRoundsReadyAndRestrictEntries -p Infra -s Infra`, add the leading `DELETE` statements, verify the SQLite table rebuild keeps the Restrict FKs.
- [ ] Step 4: Run to pass -> `Passed!  Passed: 6`; also `--filter "FullyQualifiedName~Migrations"` stays green.
- [ ] Step 5: Commit `feat: M2 migration for queue rounds, ready flag and Restrict entry FK`.

### T-023a Event repository (Level B) `[P]`

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-01, 04, 06a (list, entry count, single running event). Depends on T-022.
**Files owned (4):** Create `Domain/RepositoryInterface/IEventRepository.cs`, `Infra/Repository/EventRepository.cs`, `Contracts/DTOs/List/EventListItemDto.cs`, `Tests/Integration/Repositories/EventRepositoryTests.cs`.
**Consumes:** `AppDbContext`, `TestDbContextFactory`, `CollationConstants`.
**Produces:**
```csharp
public interface IEventRepository
{
    Task<Event?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<(IReadOnlyList<EventListItemDto> items, int totalCount)> GetPagedForListAsync(int page, int pageSize, string? searchTerm, CancellationToken ct = default); // newest scheduled start first; projects EntryCount
    Task<Event> AddAsync(Event e, CancellationToken ct = default);
    Task UpdateAsync(Event e, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<bool> NameExistsAtVenueOnDateAsync(string name, int venueId, DateTime scheduledStart, int? excludeEventId, CancellationToken ct = default); // start-of-day range + EF.Functions.Collate
    Task<bool> StartIfNoneRunningAsync(int eventId, DateTime now, CancellationToken ct = default); // transaction; false when another is Started/Paused
}
public sealed record EventListItemDto(int Id, string Name, string VenueName, DateTime? ScheduledStart, EventStatus Status, QueueMode Mode, int EntryCount);
```

- [ ] Step 1: Failing tests (each with `[AC]` line; repositories set `ModifiedAt` on every write): `GetPagedForListAsync_OrdersByScheduledStartDescending` (01), `GetPagedForListAsync_ProjectsEntryCount` (04), `NameExistsAtVenueOnDateAsync_DifferentCaseAndAccent_ReturnsTrue` (collation), `NameExistsAtVenueOnDateAsync_SameNameOtherDate_ReturnsFalse`, `StartIfNoneRunningAsync_OtherEventPaused_ReturnsFalseAndChangesNothing` (06a).
- [ ] Step 2: Run to fail: `--filter "FullyQualifiedName~EventRepositoryTests"` -> compile FAIL.
- [ ] Step 3: Implement (`AsNoTracking`, projections, no C# normalization). Step 4: Run to pass -> `Passed!  Passed: 5`. Commit `feat: event repository`.

### T-023b Queue entry repository (Level B) `[P]`

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-04c, 19a, 33, 52, 54. Depends on T-022.
**Files owned (3):** Create `Domain/RepositoryInterface/IQueueEntryRepository.cs`, `Infra/Repository/QueueEntryRepository.cs`, `Tests/Integration/Repositories/QueueEntryRepositoryTests.cs`.
**Consumes:** `AppDbContext`, `TestDbContextFactory`.
**Produces:**
```csharp
public interface IQueueEntryRepository
{
    Task<QueueEntry?> GetByIdAsync(int entryId, CancellationToken ct = default);
    Task<IReadOnlyList<QueueEntry>> GetByEventAsync(int eventId, CancellationToken ct = default); // with Person, Song, Song.Artist
    Task<bool> AnyForEventAsync(int eventId, CancellationToken ct = default);
    Task<bool> AnyForPersonAsync(int personId, CancellationToken ct = default);
    Task<int> GetMaxRoundAsync(int eventId, int personId, CancellationToken ct = default); // 0 when none, ALL statuses
    Task<QueueEntry> AddAsync(QueueEntry entry, CancellationToken ct = default);
    Task UpdateRangeAsync(IEnumerable<QueueEntry> entries, CancellationToken ct = default); // sets ModifiedAt
    Task DeleteRangeAsync(IEnumerable<int> entryIds, CancellationToken ct = default);       // Undo of Add only
    Task<string?> PickVideoIdAsync(int songId, CancellationToken ct = default);             // REQ-QUEUE-54, read-only
}
```

- [ ] Step 1: Failing tests (each with `[AC]` line): `AnyForEventAsync_EntryInAnyStatus_ReturnsTrue` (04c), `AnyForPersonAsync_PersonWithEntryInAnyStatus_ReturnsTrue` (52), `AnyForPersonAsync_PersonWithoutEntries_ReturnsFalse` (52), `GetByEventAsync_ReturnsPositionOrder` (33), `GetMaxRoundAsync_CountsRemovedAndAbsent` (19a), `UpdateRangeAsync_SetsModifiedAt`, `PickVideoIdAsync_LatestLastUsedWins_NeverUsedLast_ThenPlayCount_ThenAddedAt` (54, 4 rows), `PickVideoIdAsync_DoesNotWrite_PlayCountOrLastUsedAt` (54).
- [ ] Step 2: Run to fail: `--filter "FullyQualifiedName~QueueEntryRepositoryTests"` -> compile FAIL.
- [ ] Step 3: Implement (`AsNoTracking`, projections). Step 4: Run to pass -> `Passed!  Passed: 8`. Commit `feat: queue entry repository`.

### T-024 Person delete guard (Level A)

**Review lane:** Elevated. **Demo/AC:** REQ-QUEUE-52, 55. Depends on T-023b (`AnyForPersonAsync`); the DB-level Restrict is proven by T-022.
**Files owned (4):** Modify `Services/PersonService.cs` (`DeletePersonsAsync`); modify `Tests/Infrastructure/UnitOfWorkMocks.cs` (register an `IQueueEntryRepository` mock in the scope); create `Tests/Unit/Services/PersonServiceQueueGuardTests.cs`; create `Docs/Management/BusinessFeatures/<person-feature-folder>/changes/2026-12-18-person-delete-blocked-by-queue-history/README.md` (created by `backlog_gen.py register`; registered in `MyVocaList.sln` in that commit).
**Consumes:** `IQueueEntryRepository.AnyForPersonAsync`. `PersonService` resolves repositories from the scope `sp` inside `_uow.ExecuteAsync` (pattern at `PersonService.cs:145`): resolve `IQueueEntryRepository` there; no constructor change.

- [ ] Step 1 (before any code): confirm the person feature is shipped (its `README.md` frontmatter status; locate the folder by explicit path from `python .claude/scripts/backlog/backlog_gen.py query`, never a glob of `Docs/`). If shipped, register the change item with `python .claude/scripts/backlog/backlog_gen.py register` for `changes/2026-12-18-person-delete-blocked-by-queue-history/` (spec change before code; a shipped spec is immutable). If it is NOT shipped, write the in-place spec note (`workflow.md § Rule 3`) instead and say which path was taken in the task-log.
- [ ] Step 2: Failing tests: `DeletePersonsAsync_PersonWithQueueEntry_FailsNamingPersonAndDeletesNobody` (52; two ids, only the second has history: message `"<name> has queue history and cannot be deleted"`, `DeleteAsync` never called for either), `DeletePersonsAsync_NoQueueHistory_Deletes`, `DeletePersonsAsync_DoesNotIncrementParticipationCounters` (55).
- [ ] Step 3: Run to fail: `--filter "FullyQualifiedName~PersonServiceQueueGuardTests"`.
- [ ] Step 4: Implement the guard before any deletion. Run to pass -> `Passed!  Passed: 3`; `--filter "FullyQualifiedName~PersonServiceTests"` stays green.
- [ ] Step 5: Commit `feat: block deleting a person with queue history`.

---

## Phase 3 — Services (Level A)

Service tests use Moq for repositories and `IPersonService`; a fixed `DateTime now` is passed, or lifecycle methods take an internal `Func<DateTime> utcNow` constructor parameter defaulting to `() => DateTime.UtcNow` (the interface passes `DateTime now` only to `GetSnapshotAsync`). Services obtain repositories the way `VenueService` does; use that one pattern for every queue service.

Partial-class ownership (one writer per file at a time):
- `Services/EventService.cs`: T-030 creates it with every `IEventService` member. `GetAsync`, `GetPagedForListAsync`, `CreateAsync`, `UpdateAsync`, `DeleteAsync` are real; `StartAsync`, `PauseAsync`, `ResumeAsync`, `FinishAsync` are compiling stubs (`throw new NotImplementedException()`) that **T-031 replaces in the same file**. Stream A is its only writer.
- `Services/QueueService.cs` (`public sealed partial class QueueService`): T-032 creates it with the constructor, `AddSingerAsync`, `AddNewSingerAsync`, and a compiling stub for every other `IQueueService` member. Stream B is serialized (T-032 -> T-033 -> T-034 -> T-035 -> T-036, then T-039 in W6), and each task replaces its own stubs: T-033 moves `PromoteNextAsync`, `MoveToEndOfNext3Async`, `SetReadyAsync` into the new `QueueService.Promotion.cs` and deletes those stubs from `QueueService.cs`; T-034 implements `FinishSingerAsync`, `MarkAbsentAsync`, `RemoveAsync` in `QueueService.cs`; T-035 moves `MoveAsync`, `MoveToEndAsync` into the new `QueueService.Ordering.cs`; T-036 implements `SetSongAsync` in `QueueService.cs`; T-039 moves `GetSnapshotAsync` into the new `QueueService.Snapshot.cs`. Stubs live only inside stream branches; nothing outside a stream calls them and the wave closes only after the last task of each stream.

### T-030 `IEventService` CRUD and list (stream A)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-01, 02, 02a, 04, 04a, 04b, 04c, 05.
**Files owned (3):** Create `Domain/ServicesInterfaces/IEventService.cs`, `Services/EventService.cs`, `Tests/Unit/Services/EventServiceCrudTests.cs`.
**Consumes:** `IEventRepository`, `IQueueEntryRepository`, `IVenueRepository`.
**Produces:** `IEventService` exactly as design.md (`CreateAsync`, `UpdateAsync`, `DeleteAsync`, `StartAsync`, `PauseAsync`, `ResumeAsync`, `FinishAsync`, `GetAsync`, `GetPagedForListAsync`); the lifecycle four are stubs until T-031.

- [ ] Step 1: Failing tests, one per AC, each with its `[AC]` line: `CreateAsync_Valid_CreatesCreatedEventWithMode` (02); `CreateAsync_EmptyName_Fails_NameIsRequired`; `CreateAsync_NameOf101Chars_Fails_Max100`; `CreateAsync_UnknownVenue_Fails_SelectAVenue`; `CreateAsync_EndBefore15Minutes_Fails`; `CreateAsync_EndAfter24Hours_Fails`; `CreateAsync_DuplicateNameSameVenueDate_Fails` (message "An event with this name already exists at this venue on this date"); `UpdateAsync_Created_UpdatesFields` (02a); `UpdateAsync_StartedPausedFinished_Fails_OnlyCreatedCanBeEdited` ([Theory], 3 cases); `DeleteAsync_CreatedNoEntries_Deletes` (04); `DeleteAsync_StartedOrPaused_Fails_EndTheEventFirst` (04a, [Theory], 2 cases); `DeleteAsync_Finished_Fails` (04b); `DeleteAsync_CreatedWithEntries_Fails` (04c, entry status Removed counts); `GetPagedForListAsync_DelegatesToRepository_ReturnsItemsAndTotal` (01); each refusal asserts `DeleteAsync` on the repository never called (nothing changes).
- [ ] Step 2: Run to fail: `dotnet test Tests/MyVocaList.Tests.csproj --filter "FullyQualifiedName~EventServiceCrudTests"` -> compile FAIL.
- [ ] Step 3: Implement validation and the status guards; status checked before entry count (04a/04b before 04c); `GetPagedForListAsync` forwards to `IEventRepository.GetPagedForListAsync`.
- [ ] Step 4: Run to pass -> `Passed!  Passed: 17` (14 test methods; the two Theories count 3 + 2 cases). Commit `feat: IEventService CRUD, delete guards and list`.

### T-031 `IEventService` lifecycle (stream A, after T-030)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-06, 06a, 07, 07a, 08, 09, 10.
**Files owned (2):** Modify `Services/EventService.cs` (replace the four lifecycle stubs); create `Tests/Unit/Services/EventServiceLifecycleTests.cs`.
**Consumes:** `IEventRepository.StartIfNoneRunningAsync`, `IQueueEntryRepository.GetByEventAsync/UpdateRangeAsync`.

- [ ] Step 1: Failing tests: `StartAsync_Created_SetsStartedAndActualStart_PromotesNobody` (06); `StartAsync_EmptyQueue_Succeeds` (41/06); `StartAsync_OtherEventRunning_Fails_AnotherEventIsRunning` (06a: message "Another event is running. End it first."); `PauseAsync_Started_SetsPausedAtNow` (07); `PauseAsync_NotStarted_Fails`; `ResumeAsync_Paused_AddsClosedPauseToAccumulated_AndToSingingEntry` (08, 09: 90 s pause -> `AccumulatedPausedSeconds == 90`, Singing entry `PerformancePausedSeconds == 90`, `PausedAt == null`); `FinishAsync_WhileSinging_MarksDoneWithDurationAndAppendsNoEntry` (09; duration = end - start - paused); `FinishAsync_OpenPause_FoldsIntoAccumulatedAndEntryPaused` (09); `FinishAsync_WaitingEntriesStayWaiting` (09); `FinishAsync_StoresNoStats` (09: the entity has no stats members; compile-level plus the Done count derived); `AnyMutationOnFinishedEvent_IsRejected` (10, [Theory] Pause/Resume/Start, 3 cases).
- [ ] Step 2: Run to fail: `--filter "FullyQualifiedName~EventServiceLifecycleTests"`.
- [ ] Step 3: Implement; Start goes through `StartIfNoneRunningAsync`; Finish folds the open pause first.
- [ ] Step 4: Run to pass -> `Passed!  Passed: 13` (11 test methods; the Theory counts 3 cases). Commit `feat: IEventService lifecycle with paused-time accounting`.

### T-032 `IQueueService` add singer (stream B)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-19a, 25, 26, 27, 27a, 38 (capture on Add).
**Files owned (3):** Create `Domain/ServicesInterfaces/IQueueService.cs` (the full interface of design.md, all members, including `MoveToEndOfNext3Async(int entryId, bool extendsPrevious = false, CancellationToken ct = default)`), `Services/QueueService.cs` (see Partial-class ownership), `Tests/Unit/Services/QueueServiceAddTests.cs`.
**Consumes:** `IQueueEntryRepository`, `IEventRepository`, `IPersonService`, `IQueueUndoService` (T-010c interface).
**Produces:** `AddSingerAsync(int eventId, int personId, ct)`, `AddNewSingerAsync(int eventId, string name, ct)`; stubs for the rest, replaced by T-033..T-036 and T-039.

- [ ] Step 1: Failing tests: `AddSingerAsync_NewPerson_AppendsWaitingAtEnd_Round1` (26, 19a); `AddSingerAsync_PersonWithDoneRound1_GetsRound2`; `AddSingerAsync_PersonWithRemovedRound2_GetsRound3` (19a, Review Focus 5); `AddSingerAsync_AlreadyWaitingOrSinging_Fails_AlreadyInTheQueue` (27a, [Theory], 2 cases); `AddSingerAsync_FinishedEvent_Fails_EventIsFinished`; `AddSingerAsync_CapturesUndoAdd` (38: `Capture(eventId, UndoActionKind.Add, ..., createdEntryIds:[id])` verified); `AddNewSingerAsync_CreatesPersonThenEntry_SameStep` (27: `CreatePersonAsync` called once with the typed name); `AddNewSingerAsync_PersonValidationFails_ReturnsMessage_NoEntry` (27); `AddNewSingerAsync_Paused_Allowed` (07a). Name search stays in `IPersonService.SearchPersonsAsync(term, 20)` (25: the test is in T-048).
- [ ] Step 2: Run to fail: `--filter "FullyQualifiedName~QueueServiceAddTests"`.
- [ ] Step 3: Implement (position = current Waiting count; round = `GetMaxRoundAsync + 1`).
- [ ] Step 4: Run to pass -> `Passed!  Passed: 10` (9 test methods; the Theory counts 2 cases). Commit `feat: IQueueService add singer`.

### T-033 Promotion and Ready-check (stream B, after T-032)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-28, 29, 30, 30a, 30b, 31, 42, 38a.
**Files owned (3):** Create `Services/QueueService.Promotion.cs`; modify `Services/QueueService.cs` (delete the three moved stubs); create `Tests/Unit/Services/QueueServicePromotionTests.cs`.
**Produces:** `PromoteNextAsync(int eventId)`; `MoveToEndOfNext3Async(int entryId, bool extendsPrevious = false, CancellationToken ct = default)` **[Claude call]** (the flag is passed to `IQueueUndoService.Capture(..., extendsPrevious)` unchanged; the service never infers it); `SetReadyAsync(int entryId, bool isReady)`; internal `PromoteFirstWaitingAsync` reused by T-034.

- [ ] Step 1: Failing tests: `PromoteNextAsync_FirstReady_PromotesAndStartsTimer` (28); `PromoteNextAsync_FirstNotReady_ReturnsNeedsReadyDecisionWithCandidate_ChangesNothing` (30, 30a); `PromoteNextAsync_NoWaiting_ReturnsNothingToPromote` (28); `PromoteNextAsync_EventPaused_ReturnsBlocked_ResumeTheEventFirst` (07a); `PromoteNextAsync_SomeoneAlreadySinging_Fails`; `SetReadyAsync_OnlyOnFirstWaiting` (29: other rows refused); `MoveToEndOfNext3Async_With5Waiting_MovesToPosition3_ResetsReady_ReEvaluatesNewFirst` (30, 31); `MoveToEndOfNext3Async_With2Waiting_MovesToEnd`; `MoveToEndOfNext3Async_SingleWaitingNotReady_ReturnsNothingToMove_NoChange` (30b); `MoveToEndOfNext3Async_ChainOfThreeNotReady_ReturnsNeedsReadyDecisionWithChangedCandidate`; `MoveToEndOfNext3Async_SoleEntryOwnedByJustFinishedSinger_ReturnsNothingToMove` (30b); `MoveToEndOfNext3Async_ExtendsPreviousTrue_CapturesMoveWithExtendsPreviousTrue` (38a); `MoveToEndOfNext3Async_Default_CapturesMoveAsNewUnit` (38a).
- [ ] Step 2: Run to fail: `--filter "FullyQualifiedName~QueueServicePromotionTests"`.
- [ ] Step 3: Implement; the service, not the UI, decides loop-avoidance.
- [ ] Step 4: Run to pass -> `Passed!  Passed: 13`. Commit `feat: IQueueService promotion and Ready-check`.

### T-034 Finish, Absent, Remove (stream B, after T-033)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-18, 19, 20, 21, 07a, 28, 30, 30a, 35, 38, 42.
**Files owned (2):** Modify `Services/QueueService.cs` (replace the `FinishSingerAsync`, `MarkAbsentAsync`, `RemoveAsync` stubs); create `Tests/Unit/Services/QueueServiceFinishAbsentTests.cs`.
**Consumes:** `PromoteFirstWaitingAsync` (T-033).
**Produces:** `FinishSingerAsync(int entryId)`, `MarkAbsentAsync(int entryId)`, `RemoveAsync(int entryId)`.

- [ ] Step 1: Failing tests: `FinishSingerAsync_Singing_MarksDoneWithDuration_AppendsRoundPlusOneWaiting_NoSong_NotReady` (18); `FinishSingerAsync_WithoutSong_Works` (35); `FinishSingerAsync_NextReady_ReturnsPromoted` (28); `FinishSingerAsync_NextNotReady_ReturnsNeedsReadyDecision_DoneAndAppendedStay` (30, 30a); `FinishSingerAsync_EventPaused_ReturnsBlocked_ResumeTheEventFirst` (07a); `FinishSingerAsync_CalledTwice_AppendsExactlyOneWaitingEntry` (Review Focus 1); `FinishSingerAsync_CapturesUndoFinish_WithCreatedEntryId` (38); `FinishSingerAsync_OnlySingerInEvent_ReturnsNeedsReadyDecisionThenNothingToMove` (Review Focus 2, 30b; the second step calls `MoveToEndOfNext3Async`); `MarkAbsentAsync_Singing_MarksAbsent_NoReturnEntry_PromotesNext` (21); `MarkAbsentAsync_SingingPaused_Blocked` (07a); `MarkAbsentAsync_WaitingRow_MarksAbsent_ReturnsNothingToPromote_NoPromotion` (42); `MarkAbsentAsync_WaitingRowWhileCreatedStartedPaused_Allowed` (07a, [Theory], 3 cases); `MarkAbsentAsync_CapturesUndoAbsent` (38); `RemoveAsync_Waiting_MarksRemoved_ClosesPositionGap_NoNewEntry` (20); `RemoveAsync_Singing_Fails`; `RemoveAsync_CapturesUndoRemove` (38). (The round shown in the header is asserted in T-039.)
- [ ] Step 2: Run to fail: `--filter "FullyQualifiedName~QueueServiceFinishAbsentTests"`.
- [ ] Step 3: Implement; Finish and Absent-of-Singing call the T-033 promotion.
- [ ] Step 4: Run to pass -> `Passed!  Passed: 18` (16 test methods; the Theory counts 3 cases). Commit `feat: IQueueService finish, absent and remove`.

### T-035 Reorder (stream B, after T-034)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-31, 32, 32a, 32b, 32c, 33, 42, 42a, 38. Serialized after T-034: stream B has one writer of `QueueService.cs`.
**Files owned (3):** Create `Services/QueueService.Ordering.cs`; modify `Services/QueueService.cs` (delete the `MoveAsync`/`MoveToEndAsync` stubs); create `Tests/Unit/Services/QueueServiceOrderingTests.cs`.
**Produces:** `MoveAsync(int entryId, int newIndex)`, `MoveToEndAsync(int entryId)`; owns the reorder-resets-Ready rule (moved entry only).

- [ ] Step 1: Failing tests: `MoveAsync_ToIndex_ReordersWaitingContiguously_PersistsPositions` (32, 33); `MoveAsync_ResetsReadyOfMovedEntryOnly` (31); `MoveAsync_OtherEntryLeavesList_DoesNotResetReady` (31, through `RemoveAsync`); `MoveAsync_SingingDoneAbsentEntry_Rejected` (32); `MoveAsync_UpOneAtFirst_NoChange` and `MoveAsync_DownOneAtLast_NoChange` (32a, 32b: index +/- 1 boundaries); `MoveToEndAsync_MovesLast_ResetsReady` (32c, 42); `MoveToEndAsync_SingleWaiting_NoOp_NoUndoCaptured` (42a); `MoveAsync_CapturesUndoMove` (38); `MoveAsync_PositionsStayContiguous` ([Theory] across 4 moves, 4 cases, REQ 33).
- [ ] Step 2: Run to fail: `--filter "FullyQualifiedName~QueueServiceOrderingTests"`.
- [ ] Step 3: Implement. Step 4: Run to pass -> `Passed!  Passed: 13` (10 test methods; the Theory counts 4 cases). Commit `feat: IQueueService reorder and move to end`.

### T-036 Song per entry (stream B, after T-035)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-34, 35, 36. Serialized after T-035 (one writer of `QueueService.cs`).
**Files owned (3 to 5):** Modify `Services/QueueService.cs` (replace the `SetSongAsync` stub); create `Tests/Unit/Services/QueueServiceSongTests.cs`, `Tests/Integration/Repositories/SongRepositoryQueuePickerTests.cs`; first read the existing `GetBySearch...` members of `Domain/RepositoryInterface/ISongRepository.cs` and record in the task-log whether they match the original artist OR a catalog performer. Only if they do not, also modify `Infra/Repository/SongRepository.cs` and `ISongRepository.cs` (5 files in total, still within the cap).
**Consumes:** `ISongRepository` (existing). **Produces:** `SetSongAsync(int entryId, int? songId)`.

- [ ] Step 1: Failing tests: `SetSongAsync_Waiting_LinksSong` (34); `SetSongAsync_Singing_LinksSong` (34); `SetSongAsync_Null_ClearsLink` (34); `SetSongAsync_UnknownSong_Fails`; `SetSongAsync_DoesNotCaptureUndo_NorClearTarget` (38); `SetSongAsync_FinishedEvent_Fails`; `FinishedSinger_NextRoundEntry_HasNoSong_PreviousSongStaysOnDone` (36, asserted with T-034 fixtures); `SetSongAsync_Paused_Allowed` (07a). Repository (Level B): `SearchForPicker_ArtistMatchesPerformerInCatalog_ReturnsSong` (34).
- [ ] Step 2: Run to fail: `--filter "FullyQualifiedName~QueueServiceSongTests|FullyQualifiedName~SongRepositoryQueuePickerTests"`.
- [ ] Step 3: Implement. Step 4: Run to pass -> `Passed!  Passed: 9`. Commit `feat: IQueueService song per entry`.

### T-037 `IQueueEstimateService` (own stream, after T-010c)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-22, 22a, 22b, 23, 24, 45.
**Files owned (2):** Create `Services/QueueEstimateService.cs`, `Tests/Unit/Services/QueueEstimateServiceTests.cs`.
**Consumes:** `EstimateInput`, `IQueueEstimateService` (T-010b, T-010c). **Produces:** `DateTime? GetEstimate(EstimateInput input, DateTime now)`.

- [ ] Step 1: Failing tests (`now = 2026-12-18 20:00`): `GetEstimate_FourDone_ReturnsNull` (22a); `GetEstimate_FiveDone_AverageOverAllDone` (22); `GetEstimate_2Waiting1Singing_Average4Min_Singing1MinElapsed_ReturnsNowPlus11Min` (24: 3 x 4 - 1 = 11; the spec's "12 min - current elapsed"); `GetEstimate_NothingSingingNothingWaiting_ReturnsNull` (22b); `GetEstimate_PausedUsesPausedAtInPlaceOfNow_ConstantAcrossTwoNows` (23: same result for now = T and T + 5 min while Paused); `GetEstimate_ResumeShiftsLaterByPausedDuration` (23, pass `PausedAt` null and larger `SingingPausedSeconds`); `GetEstimate_NeverEarlierThanNow` (22); `GetEstimate_NowBeforeSingingStart_ClampsToNow` (Review Focus 4); `GetEstimate_RecomputedWithLaterNow_ReflectsRefresh` (45); `GetEstimate_DoesNotCountEntriesAFinishWouldAppend` (24).
- [ ] Step 2: Run to fail: `--filter "FullyQualifiedName~QueueEstimateServiceTests"`.
- [ ] Step 3: Implement the pure function. Step 4: Run to pass -> `Passed!  Passed: 10`. Commit `feat: queue estimate service`.

### T-038 `IQueueUndoService` (after W5)

**Review lane:** Elevated. **Demo/AC:** REQ-QUEUE-37, 38, 38a, 39, 39a, 39b, 40, 55.
**Files owned (3):** Create `Services/QueueUndoService.cs`, `Tests/Unit/Services/QueueUndoServiceTests.cs` (service logic, Moq `IServiceScopeFactory`), `Tests/Integration/UnitOfWork/QueueUndoRoundTripTests.cs` (real SQLite, real services; Undo restoring exact state).
**Consumes:** `IServiceScopeFactory`, scoped `IQueueEntryRepository` / `IEventRepository`, `IEventService`; `IQueueService.MoveToEndOfNext3Async(entryId, extendsPrevious)` (T-033). **Produces:** `Capture` (honors `extendsPrevious`: the captured move joins the previous unit instead of replacing it), `CanUndo`, `UndoAsync`, `Clear` per design.md.

- [ ] Step 1: Failing tests: `Capture_ReplacesEarlierTarget_OneLevel` (38); `Capture_ReadyTickAndSongChangeAndLifecycle_DoNotReplaceOrClearTarget` (38); `UndoFinish_RestoresSingingTimerAndDeletesAppendedEntry_AndRevertsPromotion` (39, round-trip on real SQLite: before/after row equality of Position, Status, IsReady, Round, timestamps); `UndoAbsentOfSinging_RestoresSingingAndPromotedBackToWaiting` (39); `UndoMove_RestoresPositionsAndReady` (39); `UndoRemove_RestoresWaiting` (39); `UndoAdd_DeletesEntryClosesGap_PersonRemains` (39); `UndoAdd_ThenAddSamePerson_RoundReused` (Review Focus 5); `FinishThenMoveToEndOfNext3_ExtendsPreviousTrue_IsOneUndoUnit` (38a: one Undo reverts both); `MoveToEndOfNext3_ExtendsPreviousFalse_IsItsOwnUnit` (38a); `FinishThenCancelReadyCheck_UndoRevertsOnlyFinish` (30a/38a); `UndoFinish_WhilePaused_Rejected_ResumeTheEventFirst` (39a); `UndoAbsentOfSinging_WhilePaused_Rejected` (39a); `UndoMove_WhilePaused_Allowed` (39a); `NewServiceInstance_CanUndoFalse` (39b); `Clear_OnEventFinished_RemovesTarget` (40); `UndoMove_AfterSongChangeOnMovedEntry_KeepsNewSong` (Review Focus 3); `UndoService_ResolvesScopedRepositoriesPerCall_NoCaptiveDependency` (scope created and disposed per call, verified with a counting factory).
- [ ] Step 2: Run to fail: `--filter "FullyQualifiedName~QueueUndoServiceTests|FullyQualifiedName~QueueUndoRoundTripTests"`.
- [ ] Step 3: Implement (store: `ConcurrentDictionary<int eventId, UndoUnit>`; `UndoUnit` snapshots `before` entries and `createdEntryIds`). Make the T-033..T-035 service tests that verify `Capture` calls pass with the real service via the round-trip tests.
- [ ] Step 4: Run to pass -> `Passed!  Passed: 18`. Commit `feat: queue undo service`.

### T-039 `GetSnapshotAsync` (after T-038, T-037)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-09, 11, 13, 14, 16, 19, 22a, 33, 37.
**Files owned (4):** Create `Services/QueueService.Snapshot.cs`; modify `Services/QueueService.cs` (delete the `GetSnapshotAsync` stub); create `Tests/Unit/Services/QueueServiceSnapshotTests.cs` and `Tests/Integration/UnitOfWork/QueueSnapshotPersistenceTests.cs`.
**Produces:** `GetSnapshotAsync(int eventId, DateTime now)` -> `QueueSnapshot`; consumes `IQueueEstimateService`, `IQueueUndoService.CanUndo`.

- [ ] Step 1: Failing tests: `Snapshot_Header_CountsWaitingDoneAbsent` (11); `Snapshot_Round_IsNowSingingRound_ElseLowestWaitingRound_Else1` (19, [Theory] 3 cases); `Snapshot_Elapsed_NowMinusStartMinusPaused_ZeroWhileCreated` (11); `Snapshot_UpNext_PositionOrder_First3Flagged_LaterRest` (13); `Snapshot_DoneAndAbsentLists` (14); `Snapshot_EstimateNullBelowFiveDone` (22a); `Snapshot_FinishedEvent_ShowsDerivedStats_NothingStored` (09/11); `Snapshot_CanUndoMirrorsUndoService` (37); `Snapshot_AfterAnyMutation_ReflectsNewCountsWithoutRefresh` (16: mutate through the service then re-snapshot); `GetSnapshotAsync_PausedEventReloadedInNewScope_ElapsedAndEstimateUnchanged` (Review Focus 4, 33); `Snapshot_QueueSurvivesNewScope_SameOrderRoundTimers` (33).
- [ ] Step 2: Run to fail; Step 3: implement; Step 4: pass -> `Passed!  Passed: 13` (11 test methods; the Theory counts 3 cases). Commit `feat: live queue snapshot`.

## Phase 3b — Registration and routes

### T-040 Service and repository registration (Level C, orchestrator-owned)

**Review lane:** Elevated. **Demo/AC:** REQ-QUEUE-48 (verified by the Level A service tests; DI plumbing adds no logic).
**Files owned (1):** Modify `MyVocaList/Extensions/ServiceCollectionExtensions.cs` (repositories next to `services.AddScoped<IVenueRepository, VenueRepository>()` at line 31; services next to `services.AddScoped<IVenueService, VenueService>()` at line 130). `MauiProgram.cs` is not touched here (it holds pages and ViewModels only).
**Consumes:** every type from T-023a/b and T-030..T-039. **Produces:** `IEventRepository`, `IQueueEntryRepository` Scoped; `IEventService`, `IQueueService`, `IQueueEstimateService` Scoped; `IQueueUndoService` Singleton (it resolves scoped repositories through `IServiceScopeFactory`). No pages or ViewModels.

- [ ] Step 1: Add the registrations. Step 2: `dotnet build MyVocaList.sln` -> 0 errors; run `dotnet test Tests/MyVocaList.Tests.csproj --filter "FullyQualifiedName~UnitOfWorkReadScopeTests"` (DI-sensitive existing tests) -> `Passed!`. Step 3: log the no-test decision (Level C). Commit `feat: register queue repositories and services`.

### T-054a Route constants (sequential-only, Level C)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-03 (the row tap targets `Routes.QueueLive`); no logic, no test (Level C, logged).
**Files owned (1):** Modify `MyVocaList/Navigation/Routes.cs`: add `QueuePage = "queue"` (flyout destination, mirrors `Routes.Venues = "venues"`), `EventForm = "event-form"`, `QueueLive = "queue-live"`, `QueuePerformance = "queue-performance"` (mirror `Routes.VenueForm = "venue-form"`).
**Consumes:** nothing. The `Routing.RegisterRoute` entries and the `NavigationConfig` entry need the page types and are T-054b (W15).

- [ ] Step 1: Add the four constants. Step 2: `dotnet build MyVocaList.sln` -> 0 errors. Step 3: log the no-test decision; commit `feat: queue route constants`.

---

## Phase 4 — UI (one XAML file at a time: edit, build, fix)

Common UI rules: ViewModels hold no rules (REQ-QUEUE-48); a UI task's ViewModel test mocks the service interfaces and asserts only call-and-render. Every page XAML declares `SafeAreaEdges`. Touch targets >= 48 dp (REQ-QUEUE-44). Route constants are T-054a (done before T-041a); `Routing.RegisterRoute` and the `NavigationConfig` entry are T-054b. Page and ViewModel DI registrations go into `MyVocaList/MauiProgram.cs` and are made by the XAML-page task of each page (T-041b, T-042b, T-045c, T-053b) and by T-055 for the sheet ViewModels; those tasks never run in parallel with each other.

`QueueLiveViewModel` is a `partial` class with one owner per file: `QueueLiveViewModel.cs` (T-045b creates; T-046 modifies, serialized after it), `.UpNext.cs` (T-047a), `.ReadyCheck.cs` (T-050a), `.EndEvent.cs` (T-050b), `.Sheets.cs` (T-047b), `.Primary.cs` (T-051), `.Undo.cs` (T-052). Cross-partial triggers are `partial void` hooks declared by the earlier task and implemented by exactly one later task: `OnEndEventRequested()` (declared T-045b, implemented T-050b), `OnReadyDecisionNeeded(PromotionResult result, bool afterFinish)` (declared T-046, implemented T-050a), `OnChangeSongRequested(int entryId)` and `OnAddSingerRequested()` (declared T-046 and T-045b, implemented T-047b). An unimplemented `partial void` compiles to nothing, so every task builds on its own.

### T-041a `QueueViewModel` (Level B)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-01, 02a, 03, 04, 04d, 46 (VM tests).
**Files owned (3):** Create `MyVocaList/UI/ViewModels/QueueViewModel.cs`, `Tests/Unit/ViewModels/QueueViewModelTests.cs`, `Tests/Architecture/NoNativeDialogsTests.cs`. Model on `MyVocaList/UI/ViewModels/VenuesViewModel.cs` (`CrudListViewModelBase`).
**Consumes:** `IEventService.GetPagedForListAsync` and `DeleteAsync` (T-030), `Routes.QueueLive`/`EventForm` (T-054a), `EventListItemDto`. Not registered here (T-041b).

- [ ] Step 1: Failing tests (VM): `IsEditVisible_OnlyForCreated` (02a, [Theory] 4 statuses); `IsDeleteVisible_OnlyCreatedWithZeroEntries` (04d, [Theory] 4 cases: Created/0 true, Created/3 false, Started/0 false, Finished/0 false); `Delete_Confirmed_CallsDeleteAsync_AndReloads` (04); `Delete_ServiceRefuses_ShowsServiceMessageInFeedbackLine` (04d); `TapRow_NavigatesToLiveScreenWithEventId` (03, navigation behind an interface); `Load_UsesCrudListBaseOffUiThread_ShimmerFlag` (01, mirrors the existing `CrudListViewModelBaseTests` helper); `NoDisplayAlertUsed` (46: a source-level architecture test scanning `MyVocaList/UI` for `DisplayAlert|DisplayActionSheet|DisplayPromptAsync`, in `Tests/Architecture/NoNativeDialogsTests.cs`, added once here).
- [ ] Step 2: Run to fail: `--filter "FullyQualifiedName~QueueViewModelTests|FullyQualifiedName~NoNativeDialogsTests"`.
- [ ] Step 3: Implement the ViewModel. Step 4: Run to pass -> `Passed!  Passed: 13` (7 test methods; the two Theories count 4 + 4 cases); build 0 errors. Commit `feat: QueueViewModel events list`.

### T-041b `QueuePage` XAML (Level B)

**Review lane:** Standard. **Demo/AC:** Demo statement step "create 'Open Mic Night'" lists the event; REQ-QUEUE-01, 04, 46, 49 (manual in T-060 for the visual parts). Depends on T-041a.
**Files owned (3):** Create `MyVocaList/UI/Pages/Queue/QueuePage.xaml`, `QueuePage.xaml.cs`; modify `MyVocaList/MauiProgram.cs` (`AddTransient<QueueViewModel>()`, `AddTransient<QueuePage>()`). Model on `MyVocaList/UI/Pages/Venues/VenuesPage.xaml`.

- [ ] Step 1: Build the XAML (FAB, row menu with Edit only while Created and Delete only for a deletable event, delete-event confirmation `SfBottomSheet` (the only task owning it), `SafeAreaEdges="Container"`); edit one file, build, fix, next.
- [ ] Step 2: Register the page and ViewModel; `dotnet build MyVocaList.sln` -> 0 errors; `--filter "FullyQualifiedName~QueueViewModelTests"` -> `Passed!`. Commit `feat: QueuePage events list`.

### T-042a `EventFormViewModel` (Level B)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-02, 02a, 50.
**Files owned (2):** Create `MyVocaList/UI/ViewModels/EventFormViewModel.cs`, `Tests/Unit/ViewModels/EventFormViewModelTests.cs`. Model on `VenueFormViewModel`.
**Consumes:** `IEventService` (T-030), `EventInput`, `QueueMode`, T-002 findings (segmented control).

- [ ] Step 1: Failing tests: `Save_Valid_CallsCreateAsync_AndCloses` (02); `Save_EditMode_CallsUpdateAsync_PrefilledFromEvent` (02a); `Save_ServiceReturnsFieldMessage_ShownUnderField` (validation messages verbatim); `Mode_IsRequiredTwoOptions` (50); `OpenForNonCreatedEvent_IsRefusedByService_MessageShown` (02a).
- [ ] Step 2: Run to fail `--filter "FullyQualifiedName~EventFormViewModelTests"`; Step 3: implement; Step 4: `Passed!  Passed: 5`; commit `feat: EventFormViewModel`.

### T-042b `EventFormPage` XAML (Level B)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-02, 49 (manual in T-060). Depends on T-042a, T-041b (serialized `MauiProgram.cs`), T-002.
**Files owned (3):** Create `MyVocaList/UI/Pages/Queue/EventFormPage.xaml`, `EventFormPage.xaml.cs`; modify `MyVocaList/MauiProgram.cs` (`AddTransient<EventFormViewModel>()`, `AddTransient<EventFormPage>()`). Model on `VenueFormPage`. `SafeAreaEdges="All"`.

- [ ] Step 1: Build the XAML (segmented control per T-002 findings), one file at a time. Step 2: register; build 0 errors; `--filter "FullyQualifiedName~EventFormViewModelTests"` -> `Passed!`. Commit `feat: EventFormPage`.

### T-044 Adapt `CurrentSingerCard` as the Now Singing card (Level C)

**Review lane:** Architectural. **Demo/AC:** REQ-QUEUE-12 (manual in T-060). Depends on T-040.
**Files owned (2):** Modify `MyVocaList/UI/Components/CurrentSingerCard.xaml` and `CurrentSingerCard.xaml.cs`. It does NOT touch `.claude/library/component-safety-gate.md` (T-045c is the only owner of that file).
**Consumers (Grep `CurrentSingerCard` over `*.xaml`/`*.cs` in the repo, 2026-12-18):** only its own two files; no page, view or template binds it. So it is not governed today and this change needs no four-gate run. If a consumer has appeared by dispatch time, STOP: the four-gate rule of `component-change-governance.md` applies.
**Produces:** bindable `SingerName`, `SongText` ("No song" fallback), `TimerText`, `IsEmpty` ("Nobody on stage"), commands `FinishCommand`, `AbsentCommand`, `ChangeSongCommand`, `OpenCommand` (body tap).

- [ ] Step 1: Re-run the consumer Grep (expect the two own files only). Step 2: adapt the component (MD3 terms; 48 dp targets). Step 3: build 0 errors; manual check in T-060. Step 4: log the no-test decision; commit `feat: adapt CurrentSingerCard for the Now Singing card`.

### T-045a Screen-awake service (Level C)

**Review lane:** Architectural. **Demo/AC:** REQ-QUEUE-43 (behavior tested through the interface in T-045b; manual in T-060). Depends on T-040.
**Files owned (3):** Create `Domain/ServicesInterfaces/IScreenAwakeService.cs` (`void SetKeepScreenOn(bool on)`), `MyVocaList/Services/ScreenAwakeService.cs` (wraps `DeviceDisplay.Current.KeepScreenOn`); modify `MyVocaList/Extensions/ServiceCollectionExtensions.cs` (register Singleton, next to the other MAUI-platform wrappers; the only writer in W8).

- [ ] Step 1: Add the interface and the implementation. Step 2: register; `dotnet build MyVocaList.sln` -> 0 errors. Step 3: log the no-test decision (platform wrapper, no logic); commit `feat: screen-awake service`.

### T-045b `QueueLiveViewModel` core (Level B)

**Review lane:** Architectural. **Demo/AC:** REQ-QUEUE-11, 13, 14, 16, 17b, 43, 45, 47.
**Files owned (2):** Create `MyVocaList/UI/ViewModels/QueueLiveViewModel.cs` (`public partial class`, declares `partial void OnEndEventRequested();` called by the End menu item, and `partial void OnAddSingerRequested();` called by the Add singer button), `Tests/Unit/ViewModels/QueueLiveViewModelTests.cs`.
**Consumes:** `IQueueService.GetSnapshotAsync` (T-039), `IEventService.PauseAsync/ResumeAsync` (T-031), `IScreenAwakeService` (T-045a), `QueueSnapshot`. Not registered here (T-045c).

- [ ] Step 1: Failing tests: `Header_BindsSnapshotFields` (11); `Refresh_After_AnyAction_UpdatesCountsRoundEstimate` (16, service mocked, asserts one `GetSnapshotAsync` per action); `Menu_Pause_WhileStarted_Resume_WhilePaused_End_WhileStartedOrPaused` (17b, [Theory] over Created/Started/Paused/Finished = 4 cases); `KeepScreenOn_TrueWhileStarted_FalseOtherwiseAndOnLeave` (43, fake `IScreenAwakeService`); `EstimateTimer_Ticks60s_WhileStarted_Recomputes` (45, fake timer); `FeedbackLine_ShowsTransientMessage` (47); `UpNext_First3Highlighted_LaterCollapsedByDefault` (13); `DoneAndAbsentSections_CollapsedWithCountTitles` (14).
- [ ] Step 2: run to fail `--filter "FullyQualifiedName~QueueLiveViewModelTests"`; Step 3: implement; Step 4: `Passed!  Passed: 11` (8 test methods; the Theory counts 4 cases); commit `feat: QueueLiveViewModel core`.

### T-045c `QueueLivePage` shell XAML (Level B)

**Review lane:** Architectural. **Demo/AC:** REQ-QUEUE-11, 13..16, 43, 44, 49 (manual in T-060). Depends on T-044, T-045b, T-001, T-002, T-054a.
**Files owned (4):** Create `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml`, `QueueLivePage.xaml.cs`; modify `MyVocaList/MauiProgram.cs` (`AddTransient<QueueLiveViewModel>()`, `AddTransient<QueueLivePage>()`), `.claude/library/component-safety-gate.md` (add `CurrentSingerCard` to the governed list in the same commit as its first binding; T-045c is the ONLY task that edits this file).

- [ ] Step 1: Build the XAML piece by piece (top app bar with Pause/Resume/End, header, Now Singing card bound to `CurrentSingerCard`, Up Next / Later / Done / Absent sections, feedback line, bottom app bar; expanders per T-002), `SafeAreaEdges="Container"`; build after each file. Step 2: register; build 0 errors; `--filter "FullyQualifiedName~QueueLiveViewModelTests"` -> `Passed!`. Step 3: add `CurrentSingerCard` to the governed list. Commit `feat: QueueLivePage shell`.

### T-046 Now Singing actions (Level B)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-12, 21, 34, 30 (hook state). Depends on T-045c.
**Files owned (3):** Modify `MyVocaList/UI/ViewModels/QueueLiveViewModel.cs` (Finish/Absent/Change-song commands; declares `partial void OnReadyDecisionNeeded(PromotionResult result, bool afterFinish);` and `partial void OnChangeSongRequested(int entryId);`), `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml` (bind the card commands); create `Tests/Unit/ViewModels/QueueLiveViewModelNowSingingTests.cs`.

- [ ] Step 1: Failing tests: `Finish_CallsFinishSingerAsync_RendersPromotionResult` (12, [Theory] Promoted / NothingToPromote / Blocked = 3 cases -> message); `Finish_NeedsReadyDecision_SetsCandidateAndAfterFinishTrue_CallsHook` (30: asserts `ReadyCheckCandidateEntryId` and `ReadyCheckAfterFinish == true`); `Absent_CallsMarkAbsentAsync` (21); `ChangeSong_SetsPickerTargetToSingingEntry` (34: asserts `SongPickerTargetEntryId`); `NobodySinging_ShowsNobodyOnStage` (12); `NoSong_ShowsNoSongText` (12).
- [ ] Step 2: run to fail `--filter "FullyQualifiedName~QueueLiveViewModelNowSingingTests"`, Step 3: implement, Step 4: `Passed!  Passed: 8` (6 test methods; the Theory counts 3 cases); commit `feat: Now Singing actions`.

### T-047a Up Next list, swipe, Ready, reorder (Level B)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-13, 29, 31, 32, 32a, 32b, 32c, 42, 42a, 38. **Not dispatchable until T-001 is committed**: the task builds only the branch the `findings.md` verdict selects (PASS -> drag, REQ-QUEUE-32; FAIL -> move up / down / to end, 32a..32c), and the brief must quote the verdict.
**Files owned (4):** Create `MyVocaList/UI/ViewModels/QueueLiveViewModel.UpNext.cs`, `MyVocaList/UI/Pages/Queue/UpNextRowTemplate.xaml`, `Tests/Unit/ViewModels/QueueLiveViewModelUpNextTests.cs`; modify `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml` (Up Next list; T-047a is the writer of the page in W12).

- [ ] Step 1: Failing tests (only the verdict branch is written): common: `ReadyCheckbox_OnlyOnFirstWaiting` (29); `Swipe_ExposesAbsentAndMoveToEnd` (42); `MoveToEnd_SingleRow_DisabledOrNoOp` (42a); `TickReady_CallsSetReadyAsync_NotUndoable` (38). Drag branch: `Drop_CallsMoveAsyncWithNewIndex_PersistsOnDrop` (32), `NonWaitingRows_NotDraggable` (32). Fallback branch: `MoveUp_DisabledOnFirst_MovesOneEarlier` (32a), `MoveDown_DisabledOnLast` (32b), `MoveToEnd_DisabledOnLast` (32c).
- [ ] Step 2-4: run to fail `--filter "FullyQualifiedName~QueueLiveViewModelUpNextTests"`, implement, pass (drag: `Passed: 6`; fallback: `Passed: 7`), commit `feat: Up Next list with reorder`.

### T-047b Sheet hook-ups on the live page (Level B)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-15 (Add singer button opens the sheet), 25, 34 (Change song opens the picker). Depends on T-047a, T-048, T-049, T-050a, T-050b, T-055 (needs the four sheet types and the DI registrations of the two sheet ViewModels); runs right after T-055 in W14's single stream. Scope note: the task brief for this hook-up also covers hosting the two T-050 sheets, because no other task may edit the page.
**Files owned (4):** Create `MyVocaList/UI/ViewModels/QueueLiveViewModel.Sheets.cs` (implements `OnAddSingerRequested`, `OnChangeSongRequested(int entryId)`: set `IsAddSingerSheetOpen` / `IsSongPickerSheetOpen` and the picker target, and expose the sheet ViewModels), `Tests/Unit/ViewModels/QueueLiveViewModelSheetHookupTests.cs`; modify `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml` and `QueueLivePage.xaml.cs` (host the `AddSingerSheet`, `SongPickerSheet`, `ReadyCheckSheet` and `EndEventConfirmSheet` views and bind their `IsOpen`; the code-behind resolves `AddSingerSheetViewModel` and `SongPickerSheetViewModel` from DI and sets them as the sheets' `BindingContext`, so `QueueLiveViewModel`'s constructor is unchanged).

- [ ] Step 1: Failing tests: `OnAddSingerRequested_OpensAddSingerSheet` (25); `OnChangeSongRequested_OpensSongPickerForThatEntry` (34); `AddSingerSheetClosed_RefreshesSnapshotOnce` (16); `SongPickedFromWaitingRow_TargetsThatEntry` (34).
- [ ] Step 2-4: run to fail `--filter "FullyQualifiedName~QueueLiveViewModelSheetHookupTests"`, implement (XAML one file at a time), `Passed!  Passed: 4`, commit `feat: hook the add-singer and song-picker sheets into the live page`.

### T-048 Add-singer sheet (Level B)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-25, 26, 27, 27a, 46. Depends on T-047a. Produces only its sheet, ViewModel and tests; it touches no page file, no `QueueLiveViewModel` partial and no DI file (the ViewModel is registered by T-055; the hook-up is T-047b).
**Files owned (3):** Create `MyVocaList/UI/Components/Sheets/AddSingerSheet.xaml` (+ `.xaml.cs`, counted as one file), `MyVocaList/UI/ViewModels/AddSingerSheetViewModel.cs`, `Tests/Unit/ViewModels/AddSingerSheetViewModelTests.cs`.
**Consumes:** `IPersonService.SearchPersonsAsync`, `IQueueService.AddSingerAsync/AddNewSingerAsync`.

- [ ] Step 1: Failing tests: `Typing_CallsSearchPersonsAsyncWithMax20` (25); `PickMatch_CallsAddSingerAsync_ClosesSheet` (26); `NoMatch_OffersAddTypedName_CallsAddNewSingerAsync` (27); `CreationFails_SheetStaysOpen_ShowsMessage` (27); `AlreadyInQueue_ShowsMessage_SheetBehaviorPerSpec` (27a: message in feedback line).
- [ ] Step 2-4: run to fail `--filter "FullyQualifiedName~AddSingerSheetViewModelTests"`, implement (`SfBottomSheet`; the text field follows the `SafeAreaEdges="All"` rule for text input), `Passed!  Passed: 5`, commit `feat: add-singer sheet`.

### T-049 Song picker sheet (Level B)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-34, 35, 46. Depends on T-047a, T-036. Same boundaries as T-048.
**Files owned (3):** Create `MyVocaList/UI/Components/Sheets/SongPickerSheet.xaml` (+ `.xaml.cs`, one file), `MyVocaList/UI/ViewModels/SongPickerSheetViewModel.cs`, `Tests/Unit/ViewModels/SongPickerSheetViewModelTests.cs`.
**Consumes:** `IQueueService.SetSongAsync`, the song picker search of T-036.

- [ ] Step 1: Failing tests: `Filter_ByTitleOrArtist_CallsPickerSearch` (34); `Pick_CallsSetSongAsync` (34); `NoSong_CallsSetSongAsyncNull` (34, 35); `OpenedFromWaitingRowSongArea_TargetsThatEntry` (34).
- [ ] Step 2-4: run to fail `--filter "FullyQualifiedName~SongPickerSheetViewModelTests"`, implement, `Passed!  Passed: 4`, commit `feat: song picker sheet`.

### T-050a Ready-check sheet (Level B)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-30, 30a, 30b, 38a, 46. Depends on T-046.
**Files owned (4):** Create `MyVocaList/UI/Components/Sheets/ReadyCheckSheet.xaml` (+ `.xaml.cs`, one file), `MyVocaList/UI/ViewModels/QueueLiveViewModel.ReadyCheck.cs` (implements `OnReadyDecisionNeeded`, the Move-to-end and dismiss handlers), `Tests/Unit/ViewModels/QueueLiveViewModelReadyCheckTests.cs`. The sheet view contains its own `SfBottomSheet` and is shown by the ViewModel's `IsReadyCheckSheetOpen` flag; this task does not edit the page. The page hosts it in T-047b (the single owner of `QueueLivePage.xaml(.cs)` in W14), whose brief lists all four sheet hosts.
**Consumes:** `IQueueService.MoveToEndOfNext3Async(entryId, extendsPrevious)`, `PromotionResult`.

- [ ] Step 1: Failing tests: `NeedsReadyDecision_OpensReadyCheckSheetWithCandidate` (30); `MoveToEndChosen_AfterFinish_CallsMoveToEndOfNext3AsyncWithExtendsPreviousTrue` (30, 38a); `MoveToEndChosen_OpenedFromPromote_CallsMoveToEndOfNext3AsyncWithExtendsPreviousFalse` (30, 38a); `MoveToEndChosen_ReopensIfNeedsReadyAgain_KeepsAfterFinishFlag` (30); `Dismiss_Cancel_Back_TapOutside_CallsNoService` (30a, [Theory] 3 dismissals, Moq `VerifyNoOtherCalls`); `NothingToMove_ClosesSheet_ShowsTickReadyOrAddAnotherSinger` (30b; exactly one service call, no loop logic in the UI).
- [ ] Step 2-4: run to fail `--filter "FullyQualifiedName~QueueLiveViewModelReadyCheckTests"`, implement, `Passed!  Passed: 8` (6 test methods; the Theory counts 3 cases), commit `feat: Ready-check sheet`.

### T-050b End-event confirmation sheet (Level B)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-09, 46. Depends on T-046.
**Files owned (3):** Create `MyVocaList/UI/Components/Sheets/EndEventConfirmSheet.xaml` (+ `.xaml.cs`, one file), `MyVocaList/UI/ViewModels/QueueLiveViewModel.EndEvent.cs` (implements `OnEndEventRequested`), `Tests/Unit/ViewModels/QueueLiveViewModelEndEventTests.cs`. Same hosting rule as T-050a (hosted by T-047b via `IsEndEventSheetOpen`).
**Consumes:** `IEventService.FinishAsync`.

- [ ] Step 1: Failing tests: `EndEvent_Confirmed_CallsFinishAsync_ThenReadOnly` (09); `EndEvent_Cancelled_NoCall` (09).
- [ ] Step 2-4: run to fail `--filter "FullyQualifiedName~QueueLiveViewModelEndEventTests"`, implement, `Passed!  Passed: 2`, commit `feat: end-event confirmation sheet`.

### T-051 Primary state-driven button (Level B)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-06, 06a, 41, 30. Depends on T-046, T-050a, T-047b (page writer order).
**Files owned (4):** Create `MyVocaList/UI/ViewModels/QueueLiveViewModel.Primary.cs`, `Tests/Unit/ViewModels/QueueLiveViewModelPrimaryButtonTests.cs`; modify `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml` (bottom app bar). It calls `OnReadyDecisionNeeded(result, afterFinish: false)` for a not-Ready promotion.

- [ ] Step 1: Failing tests (REQ-QUEUE-41, one [Theory] with 7 rows): Created -> "Start event" enabled even with empty queue (06); Started + singing -> "Finish"; Started + nobody singing + nothing Done/Absent + Waiting -> "Start singer"; Started + nobody singing + >= 1 Done or Absent + Waiting -> "Next singer"; Started + nobody singing + empty -> disabled; Paused -> disabled; Finished -> disabled. Plus facts: `StartSingerOrNextSinger_NextNotReady_OpensReadyCheckInsteadOfPromoting` (41, 30); `StartEvent_CallsStartAsync_NotPromote` (06); `StartEvent_OtherRunning_ShowsMessage` (06a).
- [ ] Step 2-4: run to fail `--filter "FullyQualifiedName~QueueLiveViewModelPrimaryButtonTests"`, implement (>= 56 dp, checked in T-060), `Passed!  Passed: 10` (3 facts + the 7-row Theory), commit `feat: primary state-driven button`.

### T-052 Undo control and Paused/Finished states (Level B)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-10, 15, 37, 39a, 40, 07a. Depends on T-047b, T-038, T-045c, T-051 (page writer order).
**Files owned (3):** Create `MyVocaList/UI/ViewModels/QueueLiveViewModel.Undo.cs`, `Tests/Unit/ViewModels/QueueLiveViewModelUndoTests.cs`; modify `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml` (undo control; Add singer button visibility).

- [ ] Step 1: Failing tests: `UndoButton_EnabledOnlyWhenCanUndo` (37); `Undo_CallsUndoAsync_RefreshesSnapshot` (39); `Undo_Paused_ShowsResumeTheEventFirst` (39a); `Finished_AllMutatingControlsDisabled_IncludingUndo_UndoHidden` (10, 40, [Theory] over controls); `Paused_BlocksFinishAndPromoteButtons_AllowsAddAndReady` (07a); `AddSingerButton_VisibleExceptWhenFinished` (15, [Theory] over Created/Started/Paused visible, Finished hidden = 4 cases).
- [ ] Step 2-4: run to fail `--filter "FullyQualifiedName~QueueLiveViewModelUndoTests"`, implement, pass, commit `feat: undo control and paused/finished states`. (Expected `Passed:` equals the number of Theory rows chosen for the controls plus 6; state the figure in the task-log.)

### T-053a `QueuePerformanceViewModel` (Level B)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-17, 17a, 54.
**Files owned (2):** Create `MyVocaList/UI/ViewModels/QueuePerformanceViewModel.cs`, `Tests/Unit/ViewModels/QueuePerformanceViewModelTests.cs`. Depends on T-046.
**Consumes:** `IQueueEntryRepository.PickVideoIdAsync` (through the service layer already used by the ViewModel base pattern; no new service), `Routes.YouTubePlayer` with query `v` (see `MyVocaList/Navigation/Routes.cs`), `IQueueService` finish/absent/set-song.

- [ ] Step 1: Failing tests: `Mechanical_SongWithVideo_NavigatesToYouTubePlayerWithVideoIdFromPick` (17, 54: `PickVideoIdAsync` result passed as `v`); `Mechanical_NoSong_ShowsNoVideo` and `Mechanical_SongWithoutVideo_ShowsNoVideo` (17a); `Bandoke_ShowsSongAndLyricsArea_NoVideoPanel` (17); `Bandoke_NoSong_ShowsNoSongSelected` (17a); `Buttons_StillCallFinishAbsentChangeSong_WithoutSong` (17a); `Return_DoesNotAlterState` (17: zero mutating service calls); `QueueNeverUpdatesPlayCount` (54: `ISongKaraokeUrlRepository` update members never called, Moq strict).
- [ ] Step 2-4: run to fail `--filter "FullyQualifiedName~QueuePerformanceViewModelTests"`, implement, `Passed!  Passed: 8`, commit `feat: QueuePerformanceViewModel`.

### T-053b `QueuePerformancePage` XAML (Level B)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-17, 44, 49 (manual in T-060). Depends on T-053a.
**Files owned (3):** Create `MyVocaList/UI/Pages/Queue/QueuePerformancePage.xaml`, `QueuePerformancePage.xaml.cs`; modify `MyVocaList/MauiProgram.cs` (`AddTransient<QueuePerformanceViewModel>()`, `AddTransient<QueuePerformancePage>()`). Video host: `YouTubePlayerPage` ([videos](../../data-sources/videos.md)); `MyVocaList/UI/Pages/Songs/YouTubePlayerPage.xaml` for reference.

- [ ] Step 1: Build the XAML (large buttons, video host in Mechanical, song and lyrics area in Bandoke, fallbacks), one file at a time. Step 2: register; build 0 errors; `--filter "FullyQualifiedName~QueuePerformanceViewModelTests"` -> `Passed!`. Commit `feat: QueuePerformancePage`.

### T-055 Sheet ViewModel registration (Level C, sequential-only)

**Review lane:** Standard. **Demo/AC:** none (DI plumbing; no-test decision logged). Depends on T-048, T-049.
**Files owned (1):** Modify `MyVocaList/MauiProgram.cs`: `AddTransient<AddSingerSheetViewModel>()`, `AddTransient<SongPickerSheetViewModel>()`.

- [ ] Step 1: Add the two registrations. Step 2: `dotnet build MyVocaList.sln` -> 0 errors. Step 3: log the no-test decision; commit `feat: register queue sheet view models`.

### T-054b Shell routes and flyout entry (sequential-only, Level C)

**Review lane:** Standard. **Demo/AC:** REQ-QUEUE-03; demo statement step 1 (open Queue from the flyout). Depends on T-041b, T-042b, T-045c, T-053b (needs every page type).
**Files owned (2):** Modify `MyVocaList/AppShell.xaml.cs` (add `Routing.RegisterRoute(Routes.EventForm, typeof(EventFormPage));`, `Routes.QueueLive` -> `QueueLivePage`, `Routes.QueuePerformance` -> `QueuePerformancePage`, mirroring line 26 `Routes.VenueForm`), `MyVocaList/Navigation/NavigationConfig.cs` (add `[Routes.QueuePage] = typeof(QueuePage)` to `PageTypes`, and a `MenuItemDescription("Queue", <icon>, Routes.QueuePage, navigateCommand)` in the "Management" group, mirroring Venues; the icon name follows the Material Symbols names already used in that file, chosen at implementation time and recorded in the task-log).

- [ ] Step 1: Add the registrations and the menu entry. Step 2: `dotnet build MyVocaList.sln` -> 0 errors. Step 3: log the no-test decision; commit `feat: queue routes and flyout entry`.

---

## Phase 5 — Verification

### T-060 Traceability, emulator pass, Rebuild Test

**Review lane:** Standard. **Demo/AC:** the whole demo statement; REQ-QUEUE-01..56.
**Files owned (1):** Modify `Docs/Management/BusinessFeatures/queue-management/task-log.md` (create if missing; register in `MyVocaList.sln`).
**Consumes:** every earlier task.

- [ ] Step 1: Run the full suite: `dotnet test Tests/MyVocaList.Tests.csproj` -> `Passed!` with 0 failed. Build `net10.0-android` 0 errors.
- [ ] Step 2: Generate the AC traceability matrix (AC ID | criterion | implementation location | test method) with `Grep "\[AC\] REQ-QUEUE-"` over `Tests/`; every REQ-QUEUE-01..56 has a row or an explicit manual-check row. Missing rows mean missing tests: fix before closing.
- [ ] Step 3: Manual emulator checks, results recorded in the task-log (the emulator drives with `adb`; clean `obj/bin` for `net10.0-android` first if the launch crashes): REQ-QUEUE-16 (counts, round and estimate update within 200 ms of an action, no manual refresh); REQ-QUEUE-44 (every tappable control >= 48 x 48 dp, check with layout bounds); REQ-QUEUE-41 (primary button >= 56 dp high); REQ-QUEUE-17 (Mechanical: video host opens; Bandoke: song and lyrics area, no video panel); REQ-QUEUE-12/13/14 (Now Singing card, Up Next highlight and badges, collapsed Later/Done/Absent sections with counts); REQ-QUEUE-43 (screen stays awake while Started, not while Paused/Finished); T-001 verdict path (drag or move actions) on the device.
- [ ] Step 4: Run the demo statement end to end (create "Open Mic Night", add Joao/Maria/Carlos incl. a new person, Start event, Start singer, Finish with the Ready-check branch, round-2 reappearance, reorder, Absent then Undo, 5 performances then estimate, End event read-only).
- [ ] Step 5: Rebuild Test (`spec-writing-guide.md § rebuild test`); update the feature README status and the project `README.md` if the feature status changes; `python .claude/scripts/backlog/backlog_gen.py regen`; commit `docs: queue-management verification`.

---

## Self-review

### Spec coverage (REQ-QUEUE -> task)

| REQ | Task(s) | REQ | Task(s) |
|-----|---------|-----|---------|
| 01 | T-023a, T-030, T-041a/b | 29 | T-033, T-047a |
| 02 | T-030, T-042a/b | 30 | T-033, T-046, T-050a |
| 02a | T-030, T-041a/b, T-042a/b | 30a | T-033, T-050a |
| 03 | T-041a, T-054a/b | 30b | T-033, T-050a |
| 04, 04a-c | T-023a, T-023b, T-030 | 31 | T-033, T-035 |
| 04d | T-041a/b | 32 | T-035, T-047a |
| 05 | T-020a..c, T-030 | 32a-c | T-035, T-047a |
| 06, 06a | T-023a, T-031, T-051 | 33 | T-022, T-023b, T-035, T-039 |
| 07, 07a | T-031, T-034, T-052 | 34 | T-036, T-047b, T-049 |
| 08 | T-031 | 35 | T-034, T-036 |
| 09 | T-031, T-050b | 36 | T-036 |
| 10 | T-031, T-052 | 37 | T-038, T-052 |
| 11 | T-039, T-045b | 38, 38a | T-038 (+T-033, T-034, T-035 capture, T-050a flag) |
| 12 | T-044, T-046 | 39, 39a, 39b | T-038, T-052 |
| 13, 14 | T-039, T-045b | 40 | T-038, T-052 |
| 15 | T-052 (`AddSingerButton_VisibleExceptWhenFinished`), T-047b (opens the sheet), T-048 | 41 | T-051 |
| 16 | T-039, T-045b, T-060 | 42, 42a | T-035, T-047a |
| 17, 17a | T-053a/b | 43 | T-045a/b, T-060 |
| 17b | T-045b | 44 | T-044..T-053b (design), T-060 |
| 18 | T-034 | 45 | T-037, T-045b |
| 19, 19a | T-032, T-039 | 46 | T-041a (architecture test), T-048, T-049, T-050a/b |
| 20 | T-034 | 47 | T-002, T-045b |
| 21 | T-034, T-046 | 48 | T-030..T-039 (all service tests), T-040 |
| 22, 22a, 22b | T-037 | 49 | T-041b, T-042b, T-045c, T-053b |
| 23, 24 | T-037 | 50 | T-010a, T-021, T-022, T-042a |
| 25, 26, 27, 27a | T-032, T-048 | 51 | T-020a..c |
| 28 | T-033, T-034 | 52 | T-022, T-023b, T-024 |
| 53 | T-021, T-022 | 54 | T-023b, T-053a |
| 55 | T-024, T-034 (no deletes), T-038 | 56 | T-020a..c, T-021, T-022 |

REQ-QUEUE-15 (add-singer button visible in every status except Finished) has its test in T-052 Step 1 (`AddSingerButton_VisibleExceptWhenFinished`). All 56 REQs (plus the lettered sub-requirements) are covered.

### Type consistency

- `PromotionResult(Outcome, PromotedEntryId, CandidateEntryId, Message)` is created in T-010b and consumed unchanged by T-033, T-034, T-046, T-050a, T-051.
- `Capture(int eventId, UndoActionKind kind, IReadOnlyList<QueueEntry> before, IReadOnlyList<int>? createdEntryIds = null, bool extendsPrevious = false)` is declared in T-010c and called by T-032 (Add), T-034 (Finish, Absent, Remove), T-035 (Move); `MoveToEndOfNext3Async(int entryId, bool extendsPrevious = false, CancellationToken ct = default)` (T-032 interface, T-033 implementation) passes its `extendsPrevious` parameter through unchanged, the UI (T-050a) passes `true` only when the Ready-check sheet was opened by a Finish; implemented in T-038.
- `QueueEntryStatus` Waiting/Singing/Done/Absent/Removed (0..4) is used in T-021 filters (`Status IN (0, 1)`), T-022 tests and every service.
- `EstimateInput` fields match `GetSnapshotAsync` (T-039) construction: `WaitingCount`, `IsSinging`, `SingingStart`, `SingingPausedSeconds`, `DoneDurationSeconds` (from `PerformanceDurationSeconds`).
- `IEventRepository.StartIfNoneRunningAsync` (T-023a) is the only start path used by T-031.
- `EventListItemDto.EntryCount` (T-023a) drives the T-041a delete-visibility rule, and the service re-check (T-030) uses `AnyForEventAsync` (T-023b).
- Method names and parameter lists of `IEventService` / `IQueueService` match design.md `Interfaces` exactly, including `IEventService.GetPagedForListAsync` (T-030, consumed by T-041a) and the `extendsPrevious` parameter.
