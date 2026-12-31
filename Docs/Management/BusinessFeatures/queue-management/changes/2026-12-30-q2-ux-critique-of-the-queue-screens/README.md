---
id: q2-ux-critique-of-the-queue-screens
title: Q2 UX critique of the queue screens
status: 💡 Pending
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
