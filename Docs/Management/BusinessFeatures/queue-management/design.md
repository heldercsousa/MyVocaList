# Queue Management — Design

> Draft, unshipped; rewritten in place 2026-12-17. Requirements: `requirements.md` (REQ-QUEUE-NN). Blocked on OQ-1 (base Event model) for Domain/Infra detail; names below are provisional until Helder answers.

## Architecture

DRY Onion: Domain -> Infra -> Services -> UI. Business logic (promotion, rounds, ETA, undo, Ready-check) lives in Services only (REQ-QUEUE-48).

```
Domain    QueueMode enum, EventStatus enum, QueueEntryStatus enum (Waiting, Singing, Done, Absent, Removed),
          Event (base per OQ-1), QueueEntry (Round, IsReady, Position, SongId?, start/end timestamps)
Infra     EF configuration + migration, DbSet registration, IEventRepository / IQueueEntryRepository
Services  IEventService (CRUD, lifecycle), IQueueService (add, promote, finish, absent, remove, move, ready, song),
          IQueueUndoService (single snapshot), IQueueEstimateService (average + ETA)
UI        QueuePage (events CRUD list, CrudListViewModelBase), QueueLivePage (stage screen),
          QueuePerformancePage (large buttons + video host), add-singer sheet, song picker sheet,
          confirmation sheets
```

## Current state (code facts)

See `requirements.md § Current state` and OQ-1 to OQ-5. Summary: two Event models; no drag-reorder; `CurrentSingerCard` and `NextSingerAlertService` unwired; `QueueManagementPage` unreachable.

## Interfaces (signatures provisional)

Service returns follow `(bool success, string message, T? entity)`; no exception for business failures.

- `IQueueService.AddSingerAsync(eventId, personId)` and `AddNewSingerAsync(eventId, name)` (REQ-25..27a)
- `IQueueService.StartAsync / FinishAsync / MarkAbsentAsync(eventId)` (REQ-06, 18, 21, 28)
- `IQueueService.RemoveAsync / MoveAsync(entryId, newIndex) / MoveToEndOfNext3Async(entryId)` (REQ-20, 30, 32)
- `IQueueService.SetReadyAsync(entryId, bool)`, `SetSongAsync(entryId, songId?)` (REQ-29, 34)
- `IQueueService.GetSnapshotAsync(eventId)` returns header counts, round, Now Singing, Waiting list, Done, Absent (REQ-11..16)
- `IQueueUndoService.Capture` is called inside each mutating `IQueueService` method; `UndoAsync(eventId)` (REQ-37..40)
- `IQueueEstimateService.GetEstimateAsync(eventId, now)` (REQ-22..24, 45)

## Page structure

### QueuePage (events list)
`CrudListViewModelBase`, shimmer flag, FAB to event form (Syncfusion first; MD3 FAB / list item terms), tap row -> `QueueLivePage`. Delete confirmation via `SfBottomSheet`. `EventsPage` removed with its route and DI.

### QueueLivePage (stage screen), top to bottom
1. Header: event name, LIVE chip, elapsed, Estimated completion, round, waiting/done/absent counts.
2. Now Singing card: singer, song, timer; Finish, Absent, Change song. Tap body opens `QueuePerformancePage`. (Reuse vs new: OQ-3.)
3. Up Next: drag-reorder list; first three rows highlighted; Ready tick on Next 1; swipe row for Absent / Move to end [Claude proposal].
4. Later (collapsible), Done (collapsible), Absent (collapsible).
5. Bottom bar: add-singer, one state-driven primary button [Claude proposal], Undo.

Screen awake while Started [Claude proposal].

### QueuePerformancePage
Large Finish / Absent / Change song buttons, timer, and the in-app video via `YouTubePlayerPage` for Mechanical Karaoke ([videos](../../data-sources/videos.md)); OQ-4 for Bandokê.

## Interaction flows

- **Finish:** tap Finish -> `FinishAsync` marks Singing entry Done, appends Waiting entry (round+1) at end, snapshots for Undo -> promotion: Next 1 Ready -> Singing + timer; not Ready -> bottom sheet "Move to end of Next 3" (REQ-30) -> after the choice, re-evaluate the new Next 1.
- **Add singer:** sheet -> type -> pick match or "Add <name>" -> append -> close.
- **Undo:** tap -> restore snapshot -> clear it.
- **Pause/resume:** timers derive from persisted timestamps minus accumulated paused time; no in-memory-only clock.

## State machines

Entry: `Waiting -> Singing -> Done | Absent`; `Waiting -> Removed`; guard: Waiting -> Singing only from the first Waiting position and only if event Started. Event: `Created -> Started <-> Paused -> Finished`.

## Invariants and postconditions

- At most one entry is Singing per event.
- At most one Waiting or Singing entry per (event, person).
- Waiting positions are contiguous 0..n-1 after every operation.
- Round of a person's entries is strictly increasing in creation order.
- The undo store holds at most one snapshot, scoped to one event.
- A Finished event never changes.
- After Finish of a person who was not removed, exactly one new Waiting entry for them exists.

## Key decisions

### Decision: Each round is a new entry row
**Chosen approach:** Finish keeps the Done entry and creates a fresh Waiting entry with round+1.
**Alternatives considered:** reusing one row and resetting status (loses per-performance history, which feeds future song suggestions; singer rows carry history and are never recreated, entries however are per-turn).
**Reversibility:** Reversible with effort.
**Rationale:** Duration and song per performance stay queryable; the Done list is simply the Done entries.

### Decision: Undo is an in-memory single snapshot
**Chosen approach:** `IQueueUndoService` keeps the last pre-change state of the affected entries in memory.
**Alternatives considered:** persisted undo log (survives restart, not requested; one level only).
**Reversibility:** Easily reversible.
**Rationale:** Matches the one-level decision; app restart drops Undo, queue state itself is persisted (REQ-33).

### Decision: Ready is a stored flag on the entry
**Chosen approach:** bool on `QueueEntry`, reset on any position change.
**Alternatives considered:** transient UI state (lost on resume, cannot be undone).
**Reversibility:** Easily reversible.
**Rationale:** Required by Undo snapshot and promotion logic in Services.

### Decision: QueueMode is a real enum
**Chosen approach:** `QueueMode { MechanicalKaraoke, Bandoke }` as a typed column.
**Alternatives considered:** free string (`Event.Mode` today), rejected as untestable.
**Reversibility:** Reversible with effort (migration).
**Rationale:** Helder's decision.

### Decision: Drag-reorder control is spike-gated
**Chosen approach:** spike T-001 chooses among `SfListView` item drag-and-drop and a fallback of move up / down / to end actions.
**Alternatives considered:** committing to `SfListView` now; no precedent in the app, so unverified.
**Reversibility:** Easily reversible before UI tasks start.
**Rationale:** failure of a spike escalates to Helder (workflow Rule 1).

## Governance notes

- UI Component Priority: Syncfusion first; a stock MAUI control only where Syncfusion has no equivalent. No DevExpress.
- Confirmations and pickers: `SfBottomSheet`. Snackbar only if the Syncfusion Toolkit has one (REQ-47).
- `CurrentSingerCard` change = governed-component question (OQ-3). A new component with no consumers is not governed.
- Loading follows the Venues pattern (`CrudListViewModelBase`, off UI thread, shimmer).
