# Queue Management — Tasks

Markers: `[ ]` available · `[~]` claimed · `[x]` committed · `[CANCELLED: reason]`. DRY Onion: Domain -> Infra -> Services -> UI; Wave N+1 waits for the Wave N types it consumes. `[P]` = may run in parallel within its wave. Level = testing.md risk tier (A/B/C). `MauiProgram.cs` is sequential-only: T-040 and the per-UI-task registrations (T-041, T-042, T-045, T-053) never run in parallel with each other; the orchestrator is the single owner of the file. No task starts before the spec passes spec-reviewer and Helder's gate. No open questions remain (`requirements.md § Decisions recorded`).

## Phase 0 — Spikes

- [ ] **T-001** [P] Spike: drag-reorder in `SfListView` (long-press drag within the Waiting list, persist order, Android first). Output `findings.md`. If it fails, the fallback REQ-QUEUE-32a..32c applies; failure of both escalates to Helder. REQ-QUEUE-32, 32a, 32b, 32c. Blocks T-045.
- [ ] **T-002** [P] Verify with Context7 whether the Syncfusion MAUI Toolkit has a snackbar, and which expander/segmented controls exist; record in `findings.md`. REQ-QUEUE-47, 13, 14.

## Phase 1 — Domain

- [ ] **T-010** [P] Create enum `QueueMode` (new). `EventStatus` already exists (no change). RENAME/REMAP existing `QueueEntryStatus` (Pending->Waiting, Performing->Singing, Completed->Done, Cancelled->Removed, Absent stays; integers 0..4 kept) and fix all references. Result records `PromotionResult` (with `PromotionOutcome` incl. `NothingToPromote`, `NothingToMove`), `UndoActionKind`, `QueueSnapshot`, `QueueEntryView`, `EventInput`, `EstimateInput`. Level C. REQ-QUEUE-50, 06..10, 30. Note: two types named `Event` coexist (legacy `Domain/Entity`, new `Domain/Entities`) until T-020; qualify the namespace meanwhile.
- [ ] **T-011** [P] Entity changes: `Event` (typed `Mode`, `PausedAt`, `AccumulatedPausedSeconds`; NO stats fields, REQ-QUEUE-09), `QueueEntry` (`Round`, `IsReady`, `PerformancePausedSeconds`, `PerformanceDurationSeconds`; drop `PerformanceDurationMinutes`). Level B. REQ-QUEUE-18, 19, 19a, 29, 33, 50, 09. Same two-`Event` coexistence note as T-010 applies until T-020.

## Phase 2 — Infra (sequential-only files: `AppDbContext.cs`, `Migrations/*`)

- [ ] **T-020** Depends on T-010, T-011. FIRST Infra step (migration M1): remove legacy `Domain/Entity/Event.cs` and `EventParticipation` (entities, `EventConfiguration`, `EventParticipationConfiguration`, their `DbSet<Event> Events` / `DbSet<EventParticipation>` in `AppDbContext`, and all references) so one `Event` type remains; REPOINT `Venue.Events` and `VenueConfiguration`/`QueueManagementEventConfiguration` (`HasOne(Venue).WithMany(v => v.Events)`) and `VenueRepository` (list `EventCount`, `GetByIdsWithHasEventsAsync`) to the new `Event`; set the Venue FK to Restrict; the migration drops the legacy `Events` and `EventParticipations` tables and rebuilds `QueueManagementEvents` for the FK change (table `QueueManagementEvents`, no clash). Tests: venue with a queue event cannot be deleted (real SQLite); `VenueServiceTests` still pass. Level B. REQ-QUEUE-05, 51.
- [ ] **T-021** Depends on T-020. EF configuration (the DbSets already exist, no registration step): `QueueEntryConfiguration` (default `HasDefaultValue(Waiting)`; replace filtered index `[Status] <> 4` with the unique filtered index (event, person) on Status IN (0, 1); add unique (`EventId`, `PersonId`, `Round`); replace `IX_QueueEntries_EventPosition` and `IX_QueueEntries_EventStatus` with (`EventId`, `Status`, `Position`)); `QueueManagementEventConfiguration` (`Mode` enum-to-int with default `MechanicalKaraoke`, keep `IX_QueueManagementEvents_UniqueName`). Level B. REQ-QUEUE-27a, 33, 50, 53.
- [ ] **T-022** Depends on T-021. Migration M2: first `DELETE FROM QueueEntries; DELETE FROM QueueManagementEvents;` (no writers, disposable), then `Mode` TEXT to INTEGER, add `PausedAt`, `AccumulatedPausedSeconds`, `Round`, `IsReady`, `PerformancePausedSeconds`, `PerformanceDurationSeconds`, drop `PerformanceDurationMinutes`, apply the T-021 index changes. Integration migration test on real SQLite with an old-shape row (precedent `PersonBirthDayMonthMigrationTests`); respect `MigrationsLock`. Level B. REQ-QUEUE-33, 50, 53.
- [ ] **T-023** Depends on T-022. `IEventRepository`, `IQueueEntryRepository` (real-SQLite tests; name search through collation; repositories set `ModifiedAt` on every write; the per-date name check uses a start-of-day range plus `EF.Functions.Collate`; the video pick of REQ-QUEUE-54 as a read-only query). Level B. REQ-QUEUE-01, 25, 33, 54.
- [ ] **T-024** Depends on T-021. `PersonService.DeletePersonsAsync` guard: reject deleting any person with queue entries (message naming the person, nobody deleted); real-SQLite repository test for the entry-exists check. Touches the person feature: register a `changes/` item there first. Level A. REQ-QUEUE-52, 55.

## Phase 3 — Services (Level A, full TDD, one test per AC)

- [ ] **T-030** Depends on T-023. `IEventService` CRUD and validation (messages), edit allowed ONLY while Created (Claude call, REQ-02a), delete rules. REQ-QUEUE-02, 02a, 04, 04a, 05.
- [ ] **T-031** Depends on T-030. `IEventService` lifecycle Start/Pause/Resume/Finish with paused time (writes `PerformancePausedSeconds` on resume and finish), single running event enforced via a repository transaction (`IEventRepository.StartIfNoneRunningAsync`; no DB-level guard by design), End folds an open pause into the accumulated paused time and clears `PausedAt`; End with someone Singing marks Done and appends no entry; Waiting entries stay Waiting; no stats are stored. REQ-QUEUE-06, 06a, 07, 07a, 08, 09, 10.
- [ ] **T-032** Depends on T-023. `IQueueService` add singer (existing and create-by-name via `IPersonService`), duplicate guard, round for re-add. REQ-QUEUE-19a, 25, 26, 27, 27a.
- [ ] **T-033** Depends on T-032. Promotion FIRST (DRY Onion: finish/absent consume it): `PromoteNextAsync` with `PromotionResult`, Ready-check, `MoveToEndOfNext3Async`, one-entry no-op, Ready reset on that move. REQ-QUEUE-28, 29, 30, 30a, 30b, 31, 42.
- [ ] **T-034** Depends on T-033. `IQueueService` finish with round append, mark absent (Waiting row returns `NothingToPromote`, test required; Singing row calls the T-033 promotion), remove, Paused guards. REQ-QUEUE-18, 19, 20, 21, 07a.
- [ ] **T-035** Depends on T-032. Reorder (`MoveAsync`), `MoveToEndAsync`, contiguous positions; fallback move up/down via index. Owns the reorder-resets-Ready rule (moved entry only). REQ-QUEUE-31, 32, 32a, 32b, 32c, 33, 42, 42a.
- [ ] **T-036** Depends on T-023. Song link per entry (`SetSongAsync`). REQ-QUEUE-34, 35, 36.
- [ ] **T-037** Depends on T-010. `IQueueEstimateService` as a pure function `GetEstimate(EstimateInput, now)`; frozen = stored paused seconds. REQ-QUEUE-22, 22a, 22b, 23, 24, 45. Paused: `PausedAt` replaces now. Level A (pure function; REQ-45's 60 s refresh is tested here as a recompute-with-new-now case, the timer itself is UI).
- [ ] **T-038** Depends on T-033, T-034, T-035. `IQueueUndoService` (Singleton, creates a scope per call via `IServiceScopeFactory`, no captive dependency; undo of Add deletes the entry and closes position gaps) and Capture integration (`Capture(eventId, UndoActionKind, before, createdEntryIds, extendsPrevious)`): undoable set, one unit for Finish + move, Paused rule, lost on restart, cleared at End. REQ-QUEUE-38, 38a, 39, 39a, 39b, 40, 37.
- [ ] **T-039** Depends on T-037, T-038. `GetSnapshotAsync` for the live screen (counts, round, elapsed, estimate, `CanUndo`). Level A. REQ-QUEUE-11, 13, 14, 16, 19.

## Phase 3b — Registration

- [ ] **T-040** Depends on T-023, T-030..T-039. Register repositories (Scoped), services (Scoped), `IQueueUndoService` (Singleton; it resolves scoped repositories itself through `IServiceScopeFactory`), pages and ViewModels (Transient) in `MauiProgram.cs` (sequential-only). Services/repositories only; pages and ViewModels are NOT registered here. Level C (DI plumbing; no-test decision logged; REQ-48 is verified by the Level A service tests and the UI tasks' Level B tests, no logic is added here). REQ-QUEUE-48.

## Phase 4 — UI (one XAML file at a time: edit -> build -> fix)

- [ ] **T-041** Depends on T-040. `QueuePage` events CRUD list; registers `QueuePage` + ViewModel (Transient) in `MauiProgram.cs` (`CrudListViewModelBase`, shimmer, FAB, delete-event confirmation sheet (the only task owning it), Edit offered only while Created). Level B. REQ-QUEUE-02a, 01, 03, 04, 04a, 46, 49.
- [ ] **T-042** Depends on T-041, T-002. `EventFormPage` (`SafeAreaEdges="All"`), create/edit with inline validation; registers its page + ViewModel (Transient). REQ-QUEUE-02, 02a, 49, 50.
- [CANCELLED: removed, `EventsPage` does not exist in the repo (no page, route or DI); legacy entity removal is T-020, REQ-QUEUE-05] **T-043** (empty task, number kept).
- [ ] **T-044** Depends on T-040. Adapt `CurrentSingerCard` as the Now Singing card (no consumers yet, not governed); when the queue page binds it, add it to `.claude/library/component-safety-gate.md` in the same commit. REQ-QUEUE-12.
- [ ] **T-045** Depends on T-044, T-001, T-002. `QueueLivePage` shell (registers its page + ViewModel (Transient)): top app bar (Pause/Resume/End), header, sections, feedback line, bottom app bar, wake lock, 60 s estimate refresh. REQ-QUEUE-11, 13..16, 17b, 43, 44, 45, 47, 49.
- [ ] **T-046** Depends on T-045. Now Singing actions: Finish, Absent, Change song, empty-stage state. REQ-QUEUE-12, 21.
- [ ] **T-047** Depends on T-045, T-001. Up Next list: Next-3 highlight, Ready checkbox, swipe actions, reorder (drag or move actions per T-001). REQ-QUEUE-13, 29, 31, 32, 32a, 32b, 32c, 42, 42a.
- [ ] **T-048** [P] after T-045. Add-singer sheet. REQ-QUEUE-25, 26, 27, 27a, 46.
- [ ] **T-049** [P] after T-045. Song picker sheet. REQ-QUEUE-34, 35, 46.
- [ ] **T-050** Depends on T-046. Ready-check sheet and end-event confirmation, dismiss behavior (delete-event sheet is T-041). REQ-QUEUE-09, 30, 30a, 30b, 46. The UI renders `NeedsReadyDecision` / `NothingToMove` only; no loop-avoidance logic in the UI.
- [ ] **T-051** Depends on T-046, T-050. Primary state-driven button. REQ-QUEUE-06, 41.
- [ ] **T-052** Depends on T-047, T-038, T-045. Undo control and Paused/Finished states. REQ-QUEUE-10, 37, 39a, 40.
- [ ] **T-053** Depends on T-046. `QueuePerformancePage` (registers its page + ViewModel (Transient)): large buttons, video host (`YouTubePlayerPage`, [videos](../../data-sources/videos.md)) in Mechanical Karaoke with the video chosen by REQ-QUEUE-54; song and lyrics area in Bandokê; fallbacks. REQ-QUEUE-17, 17a, 44, 54.

## Phase 5 — Verification

- [ ] **T-060** AC traceability matrix in `task-log.md`; emulator pass of the demo statement; Rebuild Test. Manual emulator checks (UI-only ACs, no automated test): REQ-QUEUE-16 (200 ms update), REQ-QUEUE-44 (48 dp touch targets), REQ-QUEUE-41 (primary button at least 56 dp high), REQ-QUEUE-17 (video host / lyrics area per mode), REQ-QUEUE-12/13/14 (card, Up Next, expandable sections; UI-only render),  REQ-QUEUE-43 (screen stays awake); record results in the task-log. REQ-QUEUE-01..55.
