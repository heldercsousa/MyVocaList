# Queue Management — Requirements

> Status: draft, unshipped (rewritten in place 2026-12-17 on Helder's decisions). Not yet through spec-reviewer or Helder's gate.
> Items marked **[Claude proposal]** are Claude's calls, not Helder's decisions; Helder accepts or strikes them at the gate.

## Overview

Karaoke queue management for live events. One active queue at a time, round-based: a singer who finishes goes back to the end of the queue automatically. The admin registers singers, tracks participation and absence, reorders the queue and sees an estimated completion time. Two queue modes: **Mechanical Karaoke** and **Bandokê** (live instrumental).

Entry point: `QueuePage` is a CRUD list of events (FAB creates an event; tapping an event opens the live screen). `EventsPage` is deleted. The live screen is a single "stage" screen operated one-handed, on a phone, in a dark room.

## Current state (code facts, 2026-12-17)

Recorded so the spec is not read as describing what exists. None of this is a decision.

- Two Event models exist: legacy `Domain/Entity/Event.cs` with `EventParticipation` (has a DbSet), and newer `Domain/Entities/Event.cs` with `QueueEntry` (migration `20260610224249`, no DbSet found in `Infra/AppDbContext.cs`).
- No drag-reorder exists in the app. `SfListView` is used only inside `CrudListView`.
- `CurrentSingerCard` (component) and `NextSingerAlertService` exist and are not wired to any page.
- `QueueManagementPage` is unreachable; the 2026-07-15 audit found no implementation ever landed.
- Singer model = existing `Person` entity (`Domain/Entity/Person.cs`).
- In-app video exists as `YouTubePlayerPage`; sources: [videos](../../data-sources/videos.md).

## Open questions for Helder (not decided here)

| # | Question | Blocks |
|---|----------|--------|
| OQ-1 | Which Event model is the base: legacy (`Entity/Event` + `EventParticipation`) or newer (`Entities/Event` + `QueueEntry`)? What happens to the other (delete, migrate, keep)? | Phase 1 (Domain/Infra) |
| OQ-2 | Drag-reorder has no precedent in the app. Accept a spike (T-001) before any UI task, with a fallback of "move up / move down / move to end" actions if drag fails the spike? | Phase 4 |
| OQ-3 | `CurrentSingerCard` is unwired. Reuse it, change it, or build the Now Singing card fresh? Changing it is a governed-component change (`component-change-governance.md`: own task, consumer map, per-consumer risk, Helder approval); it has 0 consumers today so it is not governed until a second consumer binds. | T-020 |
| OQ-4 | Does Bandokê differ from Mechanical Karaoke on the live screen (for example, no video panel in the performance view, song optional)? This spec treats the modes as a stored label plus the video panel shown only in Mechanical Karaoke **[Claude proposal]**. | REQ-QUEUE-17 |
| OQ-5 | ETA threshold: the previous spec showed the estimate after 5 completed performances. Keep 5, or lower for small events? | REQ-QUEUE-22 |

## User stories and acceptance criteria

Format: EARS (`WHEN / WHILE / IF ... SHALL`) per `spec-writing-guide.md`. IDs are `REQ-QUEUE-NN`.

### Story 1 — Events list (entry point)
As an admin, I want a list of my events so that I can create a queue or reopen one.

- **REQ-QUEUE-01** The system SHALL show `QueuePage` as a CRUD list of events (newest first), loaded off the UI thread with the shimmer pattern used by the Venues list.
- **REQ-QUEUE-02** WHEN the admin taps the FAB, the system SHALL open the event form (see Validation rules) and, on save, create the event with status Created and an empty queue.
- **REQ-QUEUE-03** WHEN the admin taps an event row, the system SHALL open the live screen for that event.
- **REQ-QUEUE-04** WHEN the admin deletes an event, the system SHALL ask for confirmation in an `SfBottomSheet` and, on confirmation, delete the event and its entries.
- **REQ-QUEUE-05** The system SHALL NOT contain an `EventsPage`; no route, DI registration or navigation entry for it remains.

### Story 2 — Event lifecycle
As an admin, I want to start, pause, resume and finish an event so that timing is accurate.

- **REQ-QUEUE-06** WHEN the admin starts a Created event, the system SHALL set status Started, record the actual start timestamp, and enable all live actions.
- **REQ-QUEUE-07** WHEN the admin pauses a Started event, the system SHALL set status Paused, freeze the Now Singing timer and the elapsed clock, and block Finish/promotion of the next singer; adding, removing, reordering and marking absent SHALL remain allowed.
- **REQ-QUEUE-08** WHEN the admin resumes a Paused event, the system SHALL set status Started and continue the frozen timers from their frozen values.
- **REQ-QUEUE-09** WHEN the admin ends a Started or Paused event, the system SHALL ask for confirmation in an `SfBottomSheet` and, on confirmation, set status Finished, record the actual end timestamp, persist completion stats (singers, performances, absent count, elapsed time) and make the screen read-only.
- **REQ-QUEUE-10** WHILE the event is Finished, the system SHALL disable every mutating action, including Undo.

### Story 3 — Live stage screen
As an admin running the night, I want one screen with everything so that I never navigate mid-show.

- **REQ-QUEUE-11** The live screen SHALL show a header with: event name, LIVE status, elapsed time (mm:ss or h:mm:ss), the Estimated completion time, the current round number, and counts of waiting, done and absent entries.
- **REQ-QUEUE-12** The live screen SHALL show a Now Singing card with: singer name, song (title and artist, or an empty-song prompt), a running performance timer, and the actions Finish, Absent and Change song.
- **REQ-QUEUE-13** The live screen SHALL show an Up Next list of Waiting entries in queue order, with the first three rows (the "Next 3") visually highlighted, and the remaining rows in a collapsible Later section.
- **REQ-QUEUE-14** The live screen SHALL show collapsible Done and Absent sections, collapsed by default.
- **REQ-QUEUE-15** The live screen SHALL show an add-singer button that is visible without scrolling in every event status except Finished.
- **REQ-QUEUE-16** WHEN the queue contents change by any action in this spec, the live screen SHALL update counts, round, and Estimated completion within 200 ms of the action completing, without a manual refresh.
- **REQ-QUEUE-17** WHEN the admin taps the Now Singing card body, the system SHALL open the performance view: large buttons for Finish, Absent and Change song, the timer, and (Mechanical Karaoke only, see OQ-4) the in-app video of the selected song via `YouTubePlayerPage` ([videos](../../data-sources/videos.md)). Returning SHALL restore the live screen without altering any state.

### Story 4 — Rounds and progression
As an admin, I want finished singers to return to the end of the queue so that the night keeps flowing without re-registering.

- **REQ-QUEUE-18** WHEN a singer is finished, the system SHALL record the end timestamp and duration, mark the entry Done, and append a new Waiting entry for the same person at the end of the queue with round number = previous round + 1 and no song.
- **REQ-QUEUE-19** The round number shown in the header SHALL be the round of the Now Singing entry, or, when nobody is singing, the lowest round among Waiting entries; it SHALL be 1 for an empty queue.
- **REQ-QUEUE-20** WHEN the admin removes a Waiting entry, the system SHALL stop that person from returning (no further entries are created for them); their Done entries remain in history. Removal SHALL be available on every Waiting row.
- **REQ-QUEUE-21** WHEN the admin marks the Now Singing entry Absent, the system SHALL mark it Absent, SHALL NOT create a new Waiting entry for that person, and SHALL promote the next singer under REQ-QUEUE-28.

### Story 5 — Estimate
- **REQ-QUEUE-22** WHEN at least 5 performances are Done (threshold: OQ-5), the system SHALL compute the average performance duration from all Done entries of the event and show Estimated completion = now + ((count of Waiting entries + 1 if someone is singing) x average) - elapsed time of the current performance (never below now); before that, the header SHALL show a placeholder instead of a time.
- **REQ-QUEUE-23** WHILE the event is Paused, the Estimated completion SHALL NOT advance as time passes.
- **REQ-QUEUE-24** The estimate SHALL cover only entries present now (this pass), not future rounds.

### Story 6 — Adding singers
- **REQ-QUEUE-25** WHEN the admin taps add-singer, the system SHALL open an `SfBottomSheet` with one text field; typing a name SHALL filter existing `Person` rows (database collation, no C# normalization).
- **REQ-QUEUE-26** WHEN the admin picks a match, the system SHALL append a Waiting entry for that person at the end of the queue and close the sheet.
- **REQ-QUEUE-27** IF no match exists, THEN the sheet SHALL offer "Add <typed name>"; WHEN tapped, the system SHALL create the `Person` with that name and append their Waiting entry in the same step, with no other form.
- **REQ-QUEUE-27a** IF the person already has a Waiting or Singing entry in this event, THEN the system SHALL reject the add with the message "Already in the queue" and not create a second entry.

### Story 7 — Promotion and Ready-check
- **REQ-QUEUE-28** WHEN the admin finishes or marks absent the Now Singing entry, the system SHALL promote the first Waiting entry to Singing if it is Ready and start its timer; IF there is no Waiting entry, THEN nobody is singing and the queue shows an empty-stage state.
- **REQ-QUEUE-29** The first Waiting entry (Next 1) SHALL show a manual "Ready" tick; the system SHALL store the flag on the entry. Entries other than Next 1 SHALL NOT show the tick.
- **REQ-QUEUE-30** IF the first Waiting entry is not Ready when promotion is due, THEN the system SHALL show an `SfBottomSheet` offering "Move to end of Next 3"; WHEN chosen, the system SHALL move that entry to position 3 of the Waiting list (or the end, if fewer than 3), and promote the new first entry under the same rule.
- **REQ-QUEUE-31** WHEN an entry changes position, its Ready flag SHALL reset to false.

### Story 8 — Reorder
- **REQ-QUEUE-32** WHEN the admin drags a Waiting row, the system SHALL reorder the Waiting entries and persist the new order on drop. Singing, Done and Absent entries SHALL NOT be draggable.
- **REQ-QUEUE-33** The system SHALL persist the queue order after every mutation so that closing and reopening the app restores the same queue, round and timers (timers are derived from persisted timestamps).

### Story 9 — Song per entry
- **REQ-QUEUE-34** WHEN the admin taps Change song (on Now Singing) or a Waiting row's song area, the system SHALL open a song picker over the `Song` catalog filterable by title or artist, and link the chosen song to that entry.
- **REQ-QUEUE-35** The song SHALL be optional on every entry; Finish SHALL work without a song.
- **REQ-QUEUE-36** Each singer's returning entry SHALL start with no song (REQ-QUEUE-18); the previous song remains on the Done entry.

### Story 10 — Undo
- **REQ-QUEUE-37** The live screen SHALL show an Undo control at the bottom while there is a reversible change.
- **REQ-QUEUE-38** WHEN the admin finishes, marks absent, moves, removes or adds, the system SHALL record that single change as the undo target, replacing any earlier one (one level only).
- **REQ-QUEUE-39** WHEN the admin taps Undo, the system SHALL restore the exact queue state from before the last change (positions, statuses, Ready flags, rounds, timer timestamps; for Finish, the singer returns to Singing with the timer resumed from its pre-finish value, and the appended next-round entry is removed) and clear the undo target.
- **REQ-QUEUE-40** IF a later action has made the last change non-reversible (event Finished), THEN the Undo control SHALL be hidden.

### Story 11 — Claude proposals (acceptance pending Helder)
- **REQ-QUEUE-41 [Claude proposal]** The live screen SHALL have one primary button, state-driven: "Start" (event Created or nobody singing and a Ready Next 1), "Finish" (someone singing), "Next" (nobody singing and Waiting entries exist). It SHALL be at least 56 dp high and sit in the thumb zone at the bottom.
- **REQ-QUEUE-42 [Claude proposal]** Swiping a Waiting row SHALL reveal two actions: Absent and Move to end. Absent on a Waiting row SHALL behave as REQ-QUEUE-21 without promotion.
- **REQ-QUEUE-43 [Claude proposal]** The system SHALL keep the screen awake while the live screen is open and the event is Started.
- **REQ-QUEUE-44 [Claude proposal]** Every tappable control on the live screen and performance view SHALL have a touch target of at least 48 x 48 dp.
- **REQ-QUEUE-45 [Claude proposal]** The Estimated completion SHALL update live every minute and on every queue change (REQ-QUEUE-16).

### Story 12 — Structural (Constitutional)
- **REQ-QUEUE-46** Every confirmation and picker SHALL use `SfBottomSheet`; the feature SHALL NOT call `DisplayAlert`, `DisplayActionSheet` or `DisplayPromptAsync`.
- **REQ-QUEUE-47** Transient feedback SHALL use a snackbar only if the Syncfusion MAUI Toolkit provides one (verify with Context7 `/syncfusion/maui-toolkit`); otherwise inline text in the live screen.
- **REQ-QUEUE-48** All business rules (promotion, rounds, ETA, undo, Ready-check) SHALL live in Services; ViewModels and pages SHALL only call them.
- **REQ-QUEUE-49** Every `ContentPage` added SHALL declare `SafeAreaEdges="Container"` (`"All"` on pages with text input).
- **REQ-QUEUE-50** Event mode SHALL be an enum `QueueMode { MechanicalKaraoke, Bandoke }` stored as a typed column, not a free string.

## Validation rules

### Event
- Name: required, 1 to 100 chars, unique per venue per scheduled date (database collation, case-insensitive).
- Venue: required, must exist.
- Scheduled start and end: required; end is at least 15 minutes after start and at most 24 hours after.
- Mode: required `QueueMode`.

### Queue entry
- Person: required, must exist.
- Event: required, status Created, Started or Paused to mutate; Finished is read-only.
- At most one entry per (event, person) in status Waiting or Singing.
- Song: optional, must exist.
- Round: integer >= 1, monotonically increasing per person within the event.
- Ready: only meaningful on the first Waiting entry.

## Business rules

- **Entry states:** Waiting -> Singing -> Done | Absent. Removed (admin removal of a Waiting entry) is terminal. Done spawns a new Waiting entry (REQ-QUEUE-18).
- **Event states:** Created -> Started <-> Paused -> Finished. Finished is read-only.
- **Duration** = end - start, excluding paused time.
- **Undo** holds one snapshot; see REQ-QUEUE-38/39.

## Out of scope

- Multi-device sync (single device; reload on resume).
- Singer self-registration or public join link.
- Event history analytics beyond the stats persisted at Finish.
- Song suggestion from a singer's history (separate item).
- Multiple concurrent active events.
- Multi-level undo.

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
| **Absent** | The singer did not come when called; no return to the queue. |
| **Performance view** | Large-button view opened by tapping Now Singing; hosts the in-app video. |
| **Estimated completion** | Time at which everyone currently Waiting or Singing will have sung, from the average duration. |
| **Undo** | Reverts the last change only. |

## Demo statement

1. Admin opens Queue, taps the FAB, creates "Open Mic Night" (Mechanical Karaoke), opens it, taps Start.
2. Adds Joao, Maria and Carlos by typing names; Carlos is a new person created in the same step.
3. Joao sings; Finish; Maria is not Ready, the sheet offers "Move to end of Next 3"; admin ticks Ready on Carlos first instead.
4. Joao reappears at the end as round 2; header shows the round and counts.
5. Admin drags a row, marks someone Absent, taps Undo; the Absent is reverted.
6. After 5 performances the Estimated completion appears; admin ends the event; screen is read-only.
