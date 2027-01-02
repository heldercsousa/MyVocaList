---
id: q2-ux-critique-of-the-queue-screens
title: Q2 UX critique of the queue screens
status: 🟡 In Progress
target: 2026-12-30
section: BusinessFeatures
parent: queue-management
goal: Rank the UX problems of the real queue screens from phone screenshots.
gate: waits for G7; run in a fresh chat
kind: change
---

# Q2 UX critique of the queue screens

Rule, source table and findings: `Docs/Management/DevCycleCraft/guidelines-live-sources/README.md`.

**Owns:** a report in this folder
**After:** G7

## Scope

Run `/sln-ux-review` on each queue screen. Starting points from the XAML, not checked on a device:
- the statistics card sits above Now Singing;
- "Later" rows show no song;
- Remove looks like the other two swipe actions;
- Next rows are 56dp high but hold a name plus a 48dp song area;
- the main button always shows a play icon;
- the bottom app bar is no longer recommended by MD3.

## Done when

Ranked findings with a screenshot each.

## Seen on the emulator (2026-12-31, build of 2026-12-21; check again on the current build)

- The status bar is the default .NET purple on every screen, not a colour of our palette.
- In Up Next, the row numbers do not line up with the names.
- The Add singer sheet opens without focus in the name field, with Cancel above the field and half of the sheet empty.
- The keyboard is light although the app is dark.

## Result (2027-01-01)

Report: `ux-review.md`, 27 ranked findings from the S23, 5 of them critical; images in `captures/`. Waits for Helder's review.

## Recheck (2027-01-02, S23, debug 0.3.0-alpha.0.371)

- **Finding 2, resolved** by the keyboard change (BUG-105). In both sheets the field and the typed text stay visible; Add singer also shows the X and the results. Left over: in Choose a song only about one and a half results fit above the keyboard.
- **Finding 20, resolved.** New Event has one Save, in the top app bar.
- **Finding 1** is BUG-119, **finding 3** is BUG-120, **finding 5** is BUG-116 (reproduced again).
- **Findings 4 and 16** wait for Helder's decision.
## Decisions (Helder, 2027-01-02)

- Findings 2 and 20 were already resolved. Findings 1, 3 and 5 are fixed (BUG-119, BUG-120, BUG-116).
- Approved: finding 4 (T-065, T-066) and finding 16 (T-067, which also settles finding 17).
