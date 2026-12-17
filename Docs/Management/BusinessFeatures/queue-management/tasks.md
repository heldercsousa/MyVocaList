# Queue Management — Tasks

Markers: `[ ]` available · `[~]` claimed · `[x]` committed · `[CANCELLED: reason]`. DRY Onion: Domain -> Infra -> Services -> UI. Blocked until Helder answers OQ-1 (see `requirements.md`). Level = testing.md risk tier. No task starts before the spec passes spec-reviewer and Helder's gate.

## Phase 0 — Spike

- [ ] **T-001** Spike: drag-reorder in `SfListView` (long-press drag within one section, persist order, Android first) with fallback of move up / down / to end. Output `findings.md`; failure escalates to Helder. Cites REQ-QUEUE-32. Blocks Phase 4 reorder tasks. (OQ-2)
- [ ] **T-002** Verify with Context7 whether the Syncfusion MAUI Toolkit has a snackbar; record the answer in `findings.md`. Cites REQ-QUEUE-47.

## Phase 1 — Domain (waits for OQ-1)

- [ ] **T-010** Enums: `QueueMode`, `EventStatus`, `QueueEntryStatus` (Waiting, Singing, Done, Absent, Removed). Level C. REQ-QUEUE-50, 06..10.
- [ ] **T-011** `QueueEntry` (Round, IsReady, Position, SongId?, timestamps, accumulated paused time) and `Event` on the base chosen in OQ-1; resolve the other model per OQ-1. Level B. REQ-QUEUE-18, 19, 29, 33, 50.

## Phase 2 — Infra

- [ ] **T-020** EF configuration, `DbSet` registration, unique index (event, person) filtered to Waiting/Singing, migration (sequential-only file registry: `AppDbContext.cs`, `Migrations/*`). Level B. REQ-QUEUE-27a, 33, 50.
- [ ] **T-021** `IEventRepository`, `IQueueEntryRepository` (real-SQLite tests; name search through collation). Level B. REQ-QUEUE-01, 25, 33.

## Phase 3 — Services (Level A, full TDD, one test per AC)

- [ ] **T-030** `IEventService`: CRUD and lifecycle Start/Pause/Resume/Finish with persisted stats and frozen timers. REQ-QUEUE-02, 04, 06..10.
- [ ] **T-031** `IQueueService` add singer (existing and create-by-name) with duplicate guard. REQ-QUEUE-25..27a.
- [ ] **T-032** `IQueueService` finish with round append, mark absent, remove. REQ-QUEUE-18..21.
- [ ] **T-033** Promotion with Ready-check and "move to end of Next 3". REQ-QUEUE-28..31.
- [ ] **T-034** Reorder and move-to-end with contiguous positions. REQ-QUEUE-32, 33, 42.
- [ ] **T-035** Song link per entry. REQ-QUEUE-34..36.
- [ ] **T-036** `IQueueEstimateService`. REQ-QUEUE-22..24, 45.
- [ ] **T-037** `IQueueUndoService` single-level snapshot across finish, absent, move, remove, add. REQ-QUEUE-37..40.
- [ ] **T-038** `IQueueService` snapshot query for the live screen (counts, round). REQ-QUEUE-11, 13, 14, 19.
- [ ] **T-039** Register services in `MauiProgram.cs` (sequential-only). Level C. All.

## Phase 4 — UI (one XAML file at a time: edit -> build -> fix)

- [ ] **T-040** `QueuePage` as events CRUD list (`CrudListViewModelBase`, shimmer, FAB, delete sheet); event form with `QueueMode` picker. REQ-QUEUE-01..04, 46, 49.
- [ ] **T-041** Delete `EventsPage`, route and DI; update navigation. REQ-QUEUE-05.
- [ ] **T-042** Decision task: Now Singing card reuse of `CurrentSingerCard` vs new component (OQ-3). If changed, a governed-component gate sequence applies (own task, consumer map, risk table, Helder approval). REQ-QUEUE-12.
- [ ] **T-043** `QueueLivePage` shell: header, sections, collapsibles, bottom bar, wake lock. REQ-QUEUE-11, 13..16, 43, 44, 49.
- [ ] **T-044** Now Singing card with timer and Finish / Absent / Change song. REQ-QUEUE-12, 21.
- [ ] **T-045** Up Next list with Next-3 highlight, Ready tick, swipe actions, and reorder (per T-001 outcome). REQ-QUEUE-13, 29, 32, 42.
- [ ] **T-046** Add-singer sheet (type to filter, add-by-name). REQ-QUEUE-25..27a, 46.
- [ ] **T-047** Song picker sheet. REQ-QUEUE-34, 35, 46.
- [ ] **T-048** Ready-check sheet and confirmations (end event) via `SfBottomSheet`. REQ-QUEUE-09, 30, 46.
- [ ] **T-049** Primary state-driven button. REQ-QUEUE-41.
- [ ] **T-050** Undo control. REQ-QUEUE-37..40.
- [ ] **T-051** `QueuePerformancePage` with large buttons and video host (`YouTubePlayerPage`, see [videos](../../data-sources/videos.md)); Bandokê handling per OQ-4. REQ-QUEUE-17.
- [ ] **T-052** Wire or retire `NextSingerAlertService` (open question for Helder; not decided here).

## Phase 5 — Verification

- [ ] **T-060** AC traceability matrix in `task-log.md`; emulator pass of the demo statement; Rebuild Test. REQ-QUEUE-01..50.
