# Queue Management — Requirements

> Status: implemented, pending close-out (revised in place 2026-12-17 and 2026-12-21 on Helder's decisions; Rebuild Test run statically 2026-12-21). REQ-QUEUE-43 and 44 are device-unverified. Not yet shipped, so edits stay in place until Helder's gate.
> Items marked **[Claude call]** are Claude's calls, not Helder's decisions; Helder accepts or strikes them at the gate.

## Overview

Karaoke queue management for live events. One active queue at a time, round-based: a singer who finishes goes back to the end of the queue automatically. The admin registers singers, tracks participation and absence, reorders the queue and sees an estimated completion time. Two queue modes: **Mechanical Karaoke** and **Bandokê** (live instrumental). Both modes use the same stage screen; Bandokê has no video panel (its performance view shows the song and a lyrics area instead).

Entry point: `QueuePage` is a CRUD list of events (FAB creates an event; tapping an event opens the live screen). No events page other than `QueuePage` exists. The live screen is a single "stage" screen operated one-handed, on a phone, in a dark room.

## Decisions recorded (Helder, 2026-12-17)

- **Event model:** the base is the newer `Domain/Entities/Event.cs` + `QueueEntry`. They are already registered in `AppDbContext` (DbSet + EF configuration). The legacy `Domain/Entity/Event.cs` + `EventParticipation` are retired: only `Venue.Events` still points at the legacy type (repointed, REQ-QUEUE-51), data is disposable (no data migration), and an EF migration drops their tables. Storage decisions: `design.md § Data storage review`.
- **Drag-reorder:** time-boxed spike T-001 first (outcome: PARTIAL PASS, drag shipped; REQ-QUEUE-32a..32c are NOT built in the UI, service-level only, kept as an unused fallback). Fallback if the spike fails: move up / move down / move to end actions (REQ-QUEUE-32a..32c, conditional on the spike outcome).
- **`CurrentSingerCard`:** reuse and adapt it. It has no consumers today, so it is not governed. Adapting it while it has no consumers is not a governed change. It becomes governed the moment a second consumer binds (the queue page is the first); per `component-change-governance.md` it SHALL then be added to the list in `.claude/library/component-safety-gate.md` in the same commit (see T-044).
- **Bandokê:** same stage screen, no video panel; the performance view shows the song and a lyrics area.
- **[Claude call]** The Estimated completion needs 5 finished performances.
- **[Claude call]** `NextSingerAlertService` stays untouched and out of the first release.

## Pre-implementation baseline (code facts, 2026-12-17; historical, superseded by the shipped code)

Recorded so the spec is not read as describing what exists.

- BOTH models are mapped today (checked 2026-12-18 in `AppDbContext.cs` and the model snapshot): legacy `Domain/Entity/Event.cs` + `EventParticipation` (tables `Events`, `EventParticipations`) and newer `Domain/Entities/Event.cs` + `QueueEntry` (tables `QueueManagementEvents`, `QueueEntries`, migration `20260610224249`; `DbSet`s via using-aliases). Nothing reads or writes either pair except `Venue.Events` (legacy type; feeds the venue list count and the venue delete guard). `Person.Participations` / `Absences` exist but nothing increments them. Newer `Event` has `Mode` as a string and no paused-time field, and its Venue FK cascades; `QueueEntry` has no Round, IsReady or paused-time fields, and its unique index (`[Status] <> 4`) would block a Done entry coexisting with the next round.
- `EventStatus` already exists. `QueueEntryStatus` already exists in `Contracts/Enums/QueueEntryStatus.cs` as Pending=0, Performing=1, Completed=2, Absent=3, Cancelled=4; `Infra/EntityEFConfig/QueueEntryConfiguration.cs` has `HasDefaultValue(QueueEntryStatus.Pending)` and a filtered index `[Status] <> 4`. This spec RENAMES/REMAPS it (Pending -> Waiting, Performing -> Singing, Completed -> Done, Cancelled -> Removed, Absent stays), keeping the integer values; only `QueueMode` is a new enum. Legacy `Event.Mode` string "VideoKaraoke" maps to `MechanicalKaraoke` (no data migration, data is disposable).
- No drag-reorder exists in the app. `SfListView` is used only inside `CrudListView`.
- `CurrentSingerCard` and `NextSingerAlertService` exist and are not wired to any page.
- `QueueManagementPage` is unreachable.
- `EventsPage` does not exist in the repo (no page, route or DI registration).
- Singer model = existing `Person` entity; creation through `IPersonService.CreatePersonAsync(fullName, ...)`.
- In-app video: `YouTubePlayerPage`, route `Routes.YouTubePlayer`, query parameter `v` (video id); sources: [videos](../../data-sources/videos.md).

## Open questions for Helder

None. The two Claude calls above are accepted or struck at the gate.

## User stories and acceptance criteria

Format: EARS per `spec-writing-guide.md`. IDs are `REQ-QUEUE-NN`.

### Story 1 — Events list (entry point)
As an admin, I want a list of my events so that I can create a queue or reopen one.

- **REQ-QUEUE-01** The system SHALL show `QueuePage` as a CRUD list of events ordered by scheduled start, newest first, loaded off the UI thread with the shimmer pattern used by the Venues list.
- **REQ-QUEUE-02** WHEN the admin taps the FAB, the system SHALL open the event form page and, on valid save, create the event with status Created, an empty queue, and the chosen mode. **[Claude call]** The new-event form SHALL default the scheduled start to the next full half hour (local time) and the end to start plus 2 hours, and SHALL leave the mode unselected so the admin must pick one; the page title SHALL be "New Event" when creating and "Edit Event" when editing (decision 2026-12-21, Rebuild Test).
- **REQ-QUEUE-02a [Claude call]** An event SHALL be editable ONLY while its status is Created. WHEN the admin opens a Created event from its row menu, the system SHALL open the event form prefilled and, on valid save, update name, venue, schedule and mode. For a Started, Paused or Finished event the row menu SHALL NOT offer Edit, and `IEventService.UpdateAsync` SHALL reject the change with "Only a Created event can be edited".
- **REQ-QUEUE-03** WHEN the admin taps an event row, the system SHALL open the live screen for that event.
- **REQ-QUEUE-04 [Claude call]** An event SHALL be deletable ONLY when its status is Created AND it has zero queue entries (no performance activity). WHEN the admin deletes such an event, the system SHALL ask for confirmation in an `SfBottomSheet` and, on confirmation, delete the event. The system SHALL never delete queue entries as a side effect of deleting an event (no cascade, REQ-QUEUE-56).
- **REQ-QUEUE-04a** IF the admin deletes a Started or Paused event, THEN `IEventService.DeleteAsync` SHALL return a failure with the message "End the event before deleting it" and change nothing.
- **REQ-QUEUE-04b [Claude call]** IF the admin deletes a Finished event, THEN `IEventService.DeleteAsync` SHALL return a failure with the message "A finished event keeps its history and cannot be deleted" and change nothing.
- **REQ-QUEUE-04c [Claude call]** IF the admin deletes a Created event that has at least one queue entry (in any entry status), THEN `IEventService.DeleteAsync` SHALL return a failure with the message "This event has queue activity and cannot be deleted" and change nothing.
- **REQ-QUEUE-04d [Claude call]** The row menu SHALL offer Delete only for a deletable event (REQ-QUEUE-04); for any other event Delete SHALL be disabled (greyed out, as the shared CRUD menu does; decision 2026-12-21, was "hidden"). IF a delete is nevertheless refused by the service, THEN the UI SHALL show the service message in the feedback line.
- **REQ-QUEUE-05** The system SHALL have no events page other than `QueuePage`. The legacy `Event` + `EventParticipation` entities and tables SHALL be removed by an EF migration, after `Venue.Events` is repointed to the new `Event` (REQ-QUEUE-51).

### Story 2 — Event lifecycle
As an admin, I want to start, pause, resume and end an event so that timing is accurate.

- **REQ-QUEUE-06** WHEN the admin taps "Start event" on a Created event, the system SHALL set status Started, record the actual start timestamp and enable all live actions. Starting an event SHALL NOT promote anyone to Singing; the first singer is promoted with the "Start singer" button (REQ-QUEUE-41) under the Ready-check (REQ-QUEUE-30).
- **REQ-QUEUE-06a** IF another event is Started or Paused, THEN starting this event SHALL be rejected with the message "Another event is running. End it first." and change nothing. At most one event is Started or Paused at a time.
- **REQ-QUEUE-07** WHEN the admin pauses a Started event, the system SHALL set status Paused and freeze the Now Singing timer and the elapsed clock.
- **REQ-QUEUE-07a** WHILE the event is Paused, the system SHALL block Finish, promotion of any singer, and Absent of the Now Singing entry (each rejected with the message "Resume the event first"); adding, removing, reordering, Absent of a Waiting row (allowed while Created, Started and Paused; Absent of the Singing entry requires Started), Ready tick and song changes SHALL remain allowed.
- **REQ-QUEUE-08** WHEN the admin resumes a Paused event, the system SHALL set status Started and continue the frozen timers from their frozen values (paused time excluded from durations).
- **REQ-QUEUE-09** WHEN the admin ends a Started or Paused event, the system SHALL ask for confirmation in an `SfBottomSheet` and, on confirmation, set status Finished, record the actual end timestamp (an open pause is first folded into the accumulated paused time) and make the screen read-only. **[Claude call]** Completion stats (performances, absent count, elapsed time) are NOT stored: they are derived from the entries and the event's timing columns and shown in the header (REQ-QUEUE-11); no distinct-singers count is shown (decision 2026-12-21, Rebuild Test). A Singing entry at that moment SHALL be marked Done with its duration up to the end, and NO next-round Waiting entry SHALL be appended for that person. Waiting entries SHALL stay Waiting. `PerformancePausedSeconds` of an entry SHALL be written when the event resumes (the closed pause is added to the Singing entry) and when the entry finishes (a still-open pause is closed first).
- **REQ-QUEUE-10** WHILE the event is Finished, the system SHALL disable every mutating action, including Undo.

### Story 3 — Live stage screen
As an admin running the night, I want one screen with everything so that I never navigate mid-show.

- **REQ-QUEUE-11** The live screen SHALL show a header with: event name, a status chip (Created, LIVE, Paused or Finished), elapsed time (mm:ss, or h:mm:ss from one hour), the Estimated completion, the current round number, and counts of Waiting, Done and Absent entries. Elapsed time SHALL equal now minus actual start minus paused time, and SHALL be 0:00 while Created; while Finished, the actual end timestamp replaces now.
- **REQ-QUEUE-12** The live screen SHALL show a Now Singing card (adapted `CurrentSingerCard`) with: singer name, song (title and artist, or the text "No song"), a running performance timer, and the actions Finish, Absent and Change song. WHEN nobody is singing, the card SHALL show the empty-stage text "Nobody on stage".
- **REQ-QUEUE-13** The live screen SHALL show an Up Next list of Waiting entries in queue order. Rows at positions 1 to 3 SHALL use the highlighted container color and a position badge; rows from position 4 SHALL follow in the same list, after a "Later" divider, so that a row can be dragged across the boundary (REQ-QUEUE-32; decision Helder, 2026-12-20; there is no collapsible Later section).
- **REQ-QUEUE-14** The live screen SHALL show expandable "Done" and "Absent" sections, collapsed by default, each titled with its count.
- **REQ-QUEUE-15** The live screen SHALL show an add-singer icon button on the leading side of the bottom app bar (visible without scrolling) in every event status except Finished.
- **REQ-QUEUE-16** WHEN the queue contents change by any action in this spec, the live screen SHALL update counts, round and Estimated completion within 200 ms of the action completing, without a manual refresh.
- **REQ-QUEUE-17** WHEN the admin taps the Now Singing card body, the system SHALL open the performance view with large Finish, Absent and Change song buttons and the timer. In Mechanical Karaoke the view SHALL also offer to open, on demand and never automatically (decision Helder, 2026-12-20), the in-app video of the entry's song via `YouTubePlayerPage` (`Routes.YouTubePlayer`, parameter `v`) when the song has a video (which one: REQ-QUEUE-54); in Bandokê the view SHALL show the song and a lyrics area and no video panel. Returning SHALL restore the live screen without altering any state.
- **REQ-QUEUE-17a** IF the Now Singing entry has no song, or the song has no video, THEN the performance view SHALL show the text "No video" (Mechanical Karaoke) or "No song selected" (Bandokê) and the buttons SHALL still work.
- **REQ-QUEUE-17b** The live screen SHALL provide event controls in a top app bar menu: Pause (while Started), Resume (while Paused), End event (while Started or Paused). While Created the primary button is "Start event", and while Paused it is "Resume" (REQ-QUEUE-41).
- **REQ-QUEUE-17c** WHEN Finish or Absent on the performance view returns NeedsReadyDecision, the system SHALL return to the live screen and open the Ready-check sheet there (REQ-QUEUE-30), exactly as if the action had been taken on the live screen; for any other outcome it SHALL return to the live screen (decision 2026-12-21, Rebuild Test).
- **REQ-QUEUE-17d** WHEN the admin presses Back while a sheet is open on the live screen, the system SHALL close that sheet, change nothing else and stay on the live screen. With no sheet open, Back SHALL leave the live screen (BUG-119).

### Story 4 — Rounds and progression
As an admin, I want finished singers to return to the end of the queue so that the night keeps flowing without re-registering.

- **REQ-QUEUE-18** WHEN a singer is finished, the system SHALL record the end timestamp and duration, mark the entry Done, and append a new Waiting entry for the same person at the end of the queue with round = previous round + 1, no song and Ready false.
- **REQ-QUEUE-19** The round number shown in the header SHALL be the round of the Now Singing entry, or, when nobody is singing, the lowest round among Waiting entries; it SHALL be 1 for an empty queue.
- **REQ-QUEUE-19a** WHEN a person with a Done, Absent or Removed entry in this event is added again, the new entry's round SHALL be that person's highest previous round + 1; a person's first entry in an event SHALL be round 1.
- **REQ-QUEUE-20** WHEN the admin removes a Waiting entry, the system SHALL mark it Removed and create no further entries for that person; their Done entries remain in history. Removal SHALL be available on every Waiting row, as a Remove swipe action next to Absent (decision 2026-12-21, Rebuild Test).
- **REQ-QUEUE-21** WHEN the admin marks the Now Singing entry Absent, the system SHALL mark it Absent, SHALL NOT create a new Waiting entry for that person, and SHALL promote the next singer under REQ-QUEUE-28.

### Story 5 — Estimate
- **REQ-QUEUE-22** WHEN at least 5 performances are Done **[Claude call]**, the system SHALL compute the average duration over all Done entries of the event and show Estimated completion = now + (count of Waiting entries + 1 if someone is singing) x average - elapsed time of the current performance, never earlier than now.
- **REQ-QUEUE-22a** WHILE fewer than 5 performances are Done, the header SHALL show the placeholder "--:--" instead of a time.
- **REQ-QUEUE-22b** WHEN nobody is singing and no entry is Waiting, the header SHALL show the Estimated completion as "--:--" (an empty queue has no estimate).
- **REQ-QUEUE-23** WHILE the event is Paused, the Estimated completion SHALL be frozen. While Paused the estimate SHALL use `PausedAt` in place of now, so the displayed completion time is constant for the whole pause and shifts later by the paused duration on resume.
- **REQ-QUEUE-24** The estimate SHALL count only entries present now (this pass); entries that a Finish would append later SHALL NOT be counted. A test with 2 Waiting, 1 Singing and average 4 min SHALL give now + 12 min - current elapsed.

### Story 6 — Adding singers
- **REQ-QUEUE-25** WHEN the admin taps add-singer, the system SHALL open an `SfBottomSheet` with one text field; typing a name SHALL filter existing `Person` rows (database collation, no C# normalization) and show at most 20 matches.
- **REQ-QUEUE-26** WHEN the admin picks a match, the system SHALL append a Waiting entry for that person at the end of the queue and close the sheet.
- **REQ-QUEUE-27** IF no match exists, THEN the sheet SHALL offer "Add <typed name>"; WHEN tapped, the system SHALL create the `Person` through `IPersonService.CreatePersonAsync` and append their Waiting entry in the same step, with no other form. The offer SHALL appear only when the search returns zero matches (decision 2026-12-21, Rebuild Test); known limitation: a new name contained in an existing one ("Ana" while "Ana Souza" exists) cannot be added from the sheet. IF person creation fails validation, THEN the sheet SHALL stay open and show the validation message.
- **REQ-QUEUE-27a** IF the person already has a Waiting or Singing entry in this event, THEN the system SHALL reject the add with the message "Already in the queue" and not create a second entry. The add-singer sheet SHALL close and the message SHALL appear in the live screen's feedback line (REQ-QUEUE-47); no sheet stays on screen (decision Helder, 2026-12-20).

### Story 7 — Promotion and Ready-check
- **REQ-QUEUE-28** WHEN the admin finishes or marks absent the Now Singing entry (or taps "Start singer" / "Next singer" with nobody singing), the system SHALL promote the first Waiting entry to Singing and start its timer only when it is Ready, otherwise it SHALL return NeedsReadyDecision (REQ-QUEUE-30); IF there is no Waiting entry, THEN nobody is singing and the live screen shows the empty-stage state.
- **REQ-QUEUE-29** The first Waiting entry (Next 1) SHALL show a manual "Ready" `SfCheckBox`; the system SHALL store the flag on the entry. Other Waiting entries SHALL NOT show the checkbox.
- **REQ-QUEUE-30** IF the first Waiting entry is not Ready when promotion is due, THEN the system SHALL return a result that makes the UI open an `SfBottomSheet` that names that singer and offers, in this order, "Start <name> now" (main button), "Move to 3rd" and "Cancel"; the move button reads "Move to end" with exactly two Waiting entries and is not shown with only one. WHEN the move is chosen, the system SHALL move that entry to position 3 of the Waiting list (or the end, if fewer than 3 are Waiting) and re-evaluate the new first entry under the same rule.
- **REQ-QUEUE-30c** WHEN "Start <name> now" is chosen, the system SHALL mark that entry Ready and promote it to Singing in one operation. IF it is no longer the first Waiting entry, or someone is already singing, THEN the system SHALL change nothing and return a message; IF the event is not Started, THEN it SHALL return Blocked as any promotion does (REQ-QUEUE-07a).
- **REQ-QUEUE-30a** WHEN the admin dismisses the Ready-check sheet ("Cancel", back or tap outside), the system SHALL change nothing: nobody is promoted and the finished singer's Done and appended entries stay as they are.
- **REQ-QUEUE-30b** IF exactly one Waiting entry exists and it is not Ready, THEN the move (REQ-QUEUE-30) SHALL be a no-op, SHALL NOT loop, and the system SHALL leave the entry first and unpromoted so the admin can tick Ready or add another singer. The Service reports this as `PromotionOutcome.NothingToMove`; the UI only renders it.
- **REQ-QUEUE-31** WHEN the admin reorders (drag or move actions, REQ-QUEUE-32, 32a..32c) or moves an entry to the end (REQ-QUEUE-42, REQ-QUEUE-30), the moved entry's Ready flag SHALL reset to false. A position shift caused only by another entry leaving the list SHALL NOT reset any Ready flag.

### Story 8 — Reorder
- **REQ-QUEUE-32** WHEN the admin drags a Waiting row and drops it, the system SHALL reorder the Waiting entries and persist the new order on drop. The row MAY be dropped at any position of the Waiting list, including across the Up Next / Later boundary; the host is not restricted (decision Helder, 2026-12-20). Singing, Done and Absent entries SHALL NOT be draggable. (Applies if spike T-001 passes.)
- **REQ-QUEUE-32a** WHERE the spike fails (conditional on T-001), each Waiting row SHALL offer "Move up", moving it one position earlier; it SHALL be disabled on the first row.
- **REQ-QUEUE-32b** WHERE the spike fails, each Waiting row SHALL offer "Move down", moving it one position later; it SHALL be disabled on the last row.
- **REQ-QUEUE-32c** WHERE the spike fails, each Waiting row SHALL offer "Move to end"; it SHALL be disabled on the last row.
- **REQ-QUEUE-33** The system SHALL persist the queue order after every mutation so that closing and reopening the app restores the same queue, round and timers (timers are derived from persisted timestamps).

### Story 9 — Song per entry
- **REQ-QUEUE-34** WHEN the admin taps Change song (on Now Singing) or a Waiting row's song area, the system SHALL open a song picker `SfBottomSheet` over the `Song` catalog filterable by title or artist (an artist matches the song's original artist or any performer in `Catalog`, by database collation), and link the chosen song to that entry. Choosing "No song" SHALL clear the link.
- **REQ-QUEUE-35** The song SHALL be optional on every entry; Finish SHALL work without a song.
- **REQ-QUEUE-36** Each singer's returning entry SHALL start with no song (REQ-QUEUE-18); the previous song remains on the Done entry.

### Story 10 — Undo
- **REQ-QUEUE-37** The live screen SHALL show an Undo icon button on the leading side of the bottom app bar, enabled only while an undo target exists.
- **REQ-QUEUE-38** The undoable actions are exactly: Finish, Absent (Now Singing or Waiting), move/reorder, Remove, Add singer. The following SHALL NOT be undoable and SHALL NOT replace or clear the undo target: Ready tick, song change, event lifecycle (start, pause, resume, end). Only the most recent undoable action is kept (one level, replacing any earlier one). A manual promotion ("Start singer" / "Next singer" with nobody singing) SHALL NOT be undoable and SHALL clear the undo target, so that Undo never deletes or moves the entry now on stage (decision 2026-12-21, Rebuild Test).
- **REQ-QUEUE-38a** A Finish that is followed by a Move-to-end of Next 3 from the Ready-check (REQ-QUEUE-30) SHALL count as one undo unit: one Undo reverts both.
- **REQ-QUEUE-38b** WHEN "Start <name> now" (REQ-QUEUE-30c) is chosen on a Ready-check opened by a Finish or by an Absent of the Now Singing entry, the start SHALL belong to that undo unit: one Undo reverts both, and the started entry returns to Waiting, not Ready. WHEN the Ready-check was opened by "Start singer" or "Next singer", the start is a manual promotion and SHALL clear the undo target (REQ-QUEUE-38).
- **REQ-QUEUE-39** WHEN the admin taps Undo, the system SHALL restore the exact queue state from before the last undoable action (positions, statuses, Ready flags, rounds, timestamps; for Finish, the singer returns to Singing with its performance start timestamp and paused seconds restored as they were, so the time between Finish and Undo counts in the performance timer (decision 2026-12-21, Rebuild Test), and the appended next-round entry and any promotion are reverted; for Add, the entry is deleted and the remaining Waiting positions are closed up with no gap, and a Person created by that Add remains) and clear the undo target.
- **REQ-QUEUE-39a** WHILE the event is Paused, Undo of a Finish or of an Absent of the Now Singing entry SHALL be rejected with "Resume the event first"; other undos SHALL be allowed.
- **REQ-QUEUE-39b** WHEN the app is closed and reopened, the undo target SHALL be gone (Undo disabled); queue state is unaffected.
- **REQ-QUEUE-40** WHEN the event becomes Finished, the system SHALL clear the undo target and hide the Undo control.

### Story 11 — Primary button and live-screen behavior
- **REQ-QUEUE-41 [Claude call]** The live screen SHALL have one primary action, an extended FAB (icon + label) on the trailing side of the bottom app bar, state-driven with distinct labels: "Start event" (event Created); "Finish" (someone singing, event Started); "Start singer" (event Started, nobody singing, no singer has sung yet in this event, Waiting entries exist); "Next singer" (event Started, nobody singing, Waiting entries exist, at least one performance Done or Absent); "Resume" (event Paused, whatever the queue holds), which resumes the event. The icon SHALL match the label: play for "Start event" and "Resume", microphone for "Start singer" and "Next singer", check for "Finish". WHEN Next 1 is not Ready, "Start singer" and "Next singer" SHALL open the Ready-check sheet (REQ-QUEUE-30) instead of promoting. "Start event" SHALL always be enabled while the event is Created, even with an empty queue (REQ-QUEUE-06). While Started, the button SHALL be disabled when nobody is singing and no entry is Waiting; it SHALL be disabled while Finished. The FAB SHALL be at least 56 dp high.
- **REQ-QUEUE-42 [Claude call]** Swiping a Waiting row SHALL reveal two actions: Absent and Move to end. Absent on a Waiting row SHALL mark it Absent without creating a return entry and without promotion (`MarkAbsentAsync` returns `NothingToPromote`); Absent on the Singing entry follows the promotion rules of REQ-QUEUE-21.
- **REQ-QUEUE-42a** IF exactly one Waiting entry exists, THEN Move to end SHALL be a no-op with no change to any state and no undo target created.
- **REQ-QUEUE-43 [Claude call]** The system SHALL keep the screen awake while the live screen is open and the event is Started.
- **REQ-QUEUE-44 [Claude call]** Every tappable control on the live screen and performance view SHALL have a touch target of at least 48 x 48 dp.
- **REQ-QUEUE-45 [Claude call]** The Estimated completion SHALL be recomputed every 60 seconds while the live screen is open and the event is Started, and on every queue change (REQ-QUEUE-16).

### Story 12 — Structural (Constitutional)
- **REQ-QUEUE-46** Every confirmation and picker SHALL use `SfBottomSheet`; the feature SHALL NOT call `DisplayAlert`, `DisplayActionSheet` or `DisplayPromptAsync`.
- **REQ-QUEUE-47** Transient feedback (for example "Already in the queue") SHALL be shown as inline text in the live screen's feedback line, replaced by a snackbar if task T-002 finds one in the Syncfusion MAUI Toolkit. Either way the message text is the one defined in the AC. The feedback line SHALL clear itself 4 seconds after it is shown.
- **REQ-QUEUE-48** All business rules (promotion, rounds, ETA, undo, Ready-check branching) SHALL live in Services; ViewModels and pages SHALL only call them and render the returned result.
- **REQ-QUEUE-49** Every `ContentPage` added SHALL declare `SafeAreaEdges="Container"` (`"All"` on pages with text input, including the event form page).
- **REQ-QUEUE-50** Event mode SHALL be an enum `QueueMode { MechanicalKaraoke, Bandoke }` stored as a typed column, not a free string.

### Story 13 — Data integrity and history (storage review, 2026-12-18) **[Claude call]**
- **REQ-QUEUE-51** The venue of an event SHALL be protected: the `QueueManagementEvents` -> `Venues` foreign key SHALL be Restrict (never cascade), `Venue.Events` SHALL be the new `Event` type, and the existing venue delete guard (venue list `EventCount`, `GetByIdsWithHasEventsAsync`) SHALL count queue events. A venue with at least one event cannot be deleted, at the service level (guard) AND at the database level (a direct `DELETE` of the venue row fails with a foreign-key violation and leaves events and entries intact).
- **REQ-QUEUE-52** IF a person has at least one queue entry, THEN `IPersonService.DeletePersonsAsync` SHALL reject deleting that person with a message naming the person ("<name> has queue history and cannot be deleted") and delete nobody in that call; no foreign-key exception reaches the user. At the database level the `QueueEntries` -> `People` foreign key is Restrict: a direct `DELETE` of the person row fails and leaves the entries intact.
- **REQ-QUEUE-53** The database SHALL reject two entries of the same person in the same event with the same round (unique index on `EventId`, `PersonId`, `Round`).
- **REQ-QUEUE-54** WHEN the performance view needs the video of a song that has several `SongKaraokeUrls` rows, the system SHALL pick the row with the latest `LastUsedAt` (rows never used last), then the highest `PlayCount`, then the latest `AddedAt`. The queue only reads `SongKaraokeUrls`; it never updates `PlayCount` or `LastUsedAt`.
- **REQ-QUEUE-55** Queue entries SHALL be the record of a person's participation: Done = participated, Absent = absent. The system SHALL NOT delete entries except by Undo of an Add (REQ-QUEUE-39) (deleting an event never deletes entries: REQ-QUEUE-04, 56), SHALL NOT maintain `Person.Participations` / `Absences`, and counts per person SHALL be derived from the entries.
- **REQ-QUEUE-56 [Claude call]** No foreign key touching `QueueManagementEvents` or `QueueEntries` SHALL cascade a delete: `QueueEntries` -> `QueueManagementEvents`, `QueueManagementEvents` -> `Venues` and `QueueEntries` -> `People` SHALL all be Restrict. A direct `DELETE` of an event that still has entries SHALL fail at the database and leave all rows intact. `QueueEntries` -> `Songs` stays SetNull (it only nulls the pointer; the entry is kept, accepted). Cascade behavior of any other relationship (Artist, Catalog, `SongKaraokeUrls`) is out of scope (design.md, Out of scope).

## Inputs, outputs, preconditions

| Operation | Inputs | Output | Preconditions |
|-----------|--------|--------|---------------|
| Create/update event | name, venueId, scheduled start/end, mode | event | validation below; update ONLY while Created (REQ-QUEUE-02a) |
| Start/Pause/Resume/End event | eventId | event | status allows it; REQ-QUEUE-06a |
| Add singer | eventId, personId or typed name | entry | event not Finished; REQ-QUEUE-27a |
| Finish / Absent | entryId | promotion result (Absent on Waiting: NothingToPromote) | Finish: entry Singing, event Started. Absent of a Waiting row: allowed while Created, Started and Paused. Absent of the Singing entry: event Started (Paused rules REQ-QUEUE-07a) |
| Promote | eventId | promotion result | event Started, nobody singing |
| Start a singer who is not Ready | entryId, whether it continues a Finish or Absent | promotion result | entry first in Waiting, event Started, nobody singing |
| Remove / Move / Ready / Song | entryId (+ index, flag, songId?) | (success, message); the screen reloads the snapshot | entry Waiting (Song also Singing); event not Finished |
| Undo | eventId | (success, message); the screen reloads the snapshot | undo target exists |

## Integration contracts

- **Person:** `IPersonService.CreatePersonAsync(fullName, ...)` (the queue passes null for the optional fields) and `SearchPersonsAsync(term, maxResults)`; rows are never recreated or edited by the queue.
- **Song / Venue:** read through `ISongRepository` and `IVenueRepository`; the queue only stores `SongId` and `VenueId`.
- **Video:** `YouTubePlayerPage` via `Routes.YouTubePlayer`, query parameter `v` = the song's video id ([videos](../../data-sources/videos.md)).

## Validation rules

### Event (messages shown inline under the field)
- Name: required, 1 to 100 chars, unique per venue per scheduled date (database collation, case-insensitive). Messages: "Name is required", "Name must be 100 characters or fewer", "An event with this name already exists at this venue on this date".
- Venue: required, must exist. Message: "Select a venue".
- Scheduled start and end: always present (non-nullable, defaulted by REQ-QUEUE-02, so no "required" message exists); end is at least 15 minutes and at most 24 hours after start. Message: "End must be 15 minutes to 24 hours after start".
- Mode: required `QueueMode`. Message: "Select a mode".
- Each rule SHALL be rejected with its message and no save (REQ-QUEUE-02, 02a).

### Queue entry
- Person: required, must exist.
- Event: status Created, Started or Paused to mutate; Finished is read-only ("The event is finished").
- At most one entry per (event, person) in status Waiting or Singing ("Already in the queue").
- Song: optional, must exist.
- Round: integer >= 1, strictly increasing per person within the event.
- Ready: only meaningful on the first Waiting entry.

## Business rules

- **Entry states:** Waiting -> Singing -> Done | Absent. Waiting -> Absent (swipe) and Waiting -> Removed are terminal. Done spawns a new Waiting entry (REQ-QUEUE-18).
- **Event states:** Created -> Started <-> Paused -> Finished. Finished is read-only. One Started or Paused event at a time.
- **Duration** = end - start, excluding paused time.

## Out of scope

- Multi-device sync (single device; reload on resume).
- Singer self-registration or public join link.
- Event history analytics beyond the counts and elapsed time derived in the header.
- Dropping the unused stored counters `Person.Participations` / `Absences` (separate change item under the person feature; the queue does not maintain them).
- Song suggestion from a singer's history (separate item).
- Multiple concurrent active events.
- Multi-level undo; undo persistence across app restart.
- `NextSingerAlertService` (stays untouched and unwired in the first release) **[Claude call]**.

## Domain vocabulary

| Term | Definition |
|------|-----------|
| **Event** | One karaoke session at a venue, with a `QueueMode`, scheduled and actual timing. |
| **Queue mode** | Mechanical Karaoke (backing tracks) or Bandokê (live instrumental). |
| **Queue entry** | One turn of one `Person` in one event, with a status, round and optional song. |
| **Singer** | A `Person` who has an entry in an event. |
| **Waiting / Singing / Done / Absent / Removed** | The entry states (see Business rules). |
| **Round** | The pass number of an entry; a finished singer's next entry is the next round. |
| **Now Singing** | The one entry with status Singing. |
| **Up Next** | The ordered Waiting entries; **Next 3** = the first three; **Later** = the rest. |
| **Ready** | Manual tick on Next 1 meaning the singer is at hand. |
| **Ready-check** | The sheet shown when promotion is due and Next 1 is not Ready. |
| **Absent** | The singer did not come when called; no return to the queue. |
| **Start event / Start singer / Next singer** | Starting the event is a lifecycle step; Start singer promotes the first singer; Next singer promotes the following one. |
| **Performance view** | Large-button view opened by tapping Now Singing; video (Mechanical Karaoke) or song and lyrics (Bandokê). |
| **Event form page** | Full page to create or edit an event (name, venue, schedule, mode). |
| **Estimated completion** | Time at which everyone currently Waiting or Singing will have sung, from the average duration. |
| **Undo unit** | The set of changes reverted by one Undo tap. |

## Demo statement

1. Admin opens Queue, taps the FAB, creates "Open Mic Night" (Mechanical Karaoke), opens it, taps "Start event".
2. Adds Joao, Maria and Carlos by typing names; Carlos is a new person created in the same step.
3. Ticks Ready on Joao, taps "Start singer"; Joao sings; Finish; Maria is not Ready, the sheet offers "Move to end of Next 3"; admin ticks Ready on Carlos first instead.
4. Joao reappears at the end as round 2; header shows the round and counts.
5. Admin reorders a row (drag, or move actions per T-001), marks someone Absent, taps Undo; the Absent is reverted.
6. After 5 performances the Estimated completion appears; admin ends the event; screen is read-only.
