# Queue Management — spec changelog

Post-approval changes to the specs in this folder, recorded in-place.

| Date | Change | Effect on specs |
|------|--------|-----------------|
| 2026-12-17 | In-place revision of requirements.md and design.md on Helder's decisions (see the note at the top of requirements.md). | requirements.md, design.md |
| 2026-12-18 | Data storage review additions: Story 13 and REQ-QUEUE-51..56. | requirements.md, design.md |
| 2026-12-20 | T-042a2 (venue picker surface on EventFormViewModel) added to tasks.md because the plan lacked one; T-042b now depends on it. | tasks.md |
| 2026-12-20 | BUG-106 registered (Add event crashes on EventFormPage XAML load); see `bugs/2026-12-20-BUG-106-...`. | none |
| 2026-12-20 | T-060 annotated: emulator pass waived by Helder, manual rows stay UNVERIFIED. | tasks.md |
| 2026-12-20 | In-place NOTE on T-020c, T-022 (tasks.md) and the migration list (design.md): implementation used ONE combined migration `20261220011012_RetireLegacyEventAndRestrictVenueFk` instead of M1 + M2 (task-log.md section 3). Acceptance criteria untouched. | tasks.md, design.md |
| 2026-12-20 | Rebuild Test decisions by Helder: REQ-QUEUE-32 drag may drop anywhere in the Waiting list (across Up Next / Later); REQ-QUEUE-27a the add-singer sheet closes and the message shows in the feedback line; video opens on demand (design.md note, REQ-QUEUE-17 unchanged); row actions use the shared CRUD overflow menu and delete confirm sheet (design.md note, REQ-QUEUE-04d unchanged). Feedback line clears after 4 s (REQ-QUEUE-47 gave no duration). Live screen: Up Next and Later merged into one Waiting list, Later expander removed (design.md section 4-5). | requirements.md, design.md |
| 2026-12-21 | Autonomous decisions (Helder authorised, MD3): live-screen bottom bar is an MD3 bottom app bar with Undo / Add singer icon buttons and the main action as an extended FAB (design.md section 4-7; REQ-QUEUE-15 wording already matches); REQ-QUEUE-04d Delete is disabled (greyed) instead of hidden, as the shared CRUD menu does; Finish/Absent disabled while Paused (REQ-QUEUE-07a, code aligned); Add singer sheet actions moved above the field so the keyboard cannot hide them. | requirements.md, design.md |
| 2026-12-21 | Wording follow-ups of the same decisions: REQ-QUEUE-13 (one Waiting list with a Later divider, no collapsible Later) and REQ-QUEUE-17 (video opens on demand). Emulator pass found and fixed BUG-106..114 (code brought in line with the existing spec; no acceptance criteria changed). | requirements.md |
| 2026-12-21 | Rebuild Test follow-ups: REQ-QUEUE-41/15/37 now name the extended FAB and leading icon buttons; T-001 outcome recorded (drag shipped, REQ-QUEUE-32a..c service-level only); stale baseline section relabelled; status lines updated. | requirements.md, design.md |
