---
id: f1-spike-use-the-syncfusion-autocomplete-without-workarounds
title: "F1 Spike: use the Syncfusion autocomplete without workarounds"
status: ✅ Done
target: 2026-12-30
section: DevCycleCraft
parent: autocomplete-component
goal: Find out which workarounds in the shared autocomplete field the control makes unnecessary.
gate: waits for G6
closed: 2026-12
kind: change
---

# F1 Spike: use the Syncfusion autocomplete without workarounds

Rule, source table and findings: `Docs/Management/DevCycleCraft/guidelines-live-sources/README.md`.

**Owns:** `findings.md` in this folder
**After:** G6

## Scope

Time-box: 2 hours. Test on a device:
- native selection instead of cancelling it, including picking the same option twice (BUG-061);
- the Toolkit's own `SfTextInputLayout`, to see whether it reads our theme keys;
- one fixed row height against large fonts and 56dp images;
- a locked state that does not dig into the control's visual tree.

Gemini's critique was checked. Valid: tree digging, blur timer, coupling. Wrong: `IsEnabled` for read-only, `SelectionTextHighlightColor` for the caret. Already done: `TextSearchMode="Contains"`, empty `NoResultsFoundText`.

## Done when

Each question has an answer with evidence.
