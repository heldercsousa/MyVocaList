---
id: f3-reduce-outlinedtextfield-to-a-plain-search-input
title: F3 Reduce OutlinedTextField to a plain search input
status: 🟡 In Progress
target: 2026-12-30
section: DevCycleCraft
parent: autocomplete-component
goal: Remove the unused outlined mode, or replace the component if Syncfusion covers the borderless search field.
gate: waits for G6
kind: change
---

# F3 Reduce OutlinedTextField to a plain search input

Rule, source table and findings: `Docs/Management/DevCycleCraft/guidelines-live-sources/README.md`.

**Owns:** `OutlinedTextField*`, `SearchBar.xaml`, `SearchAppBar.xaml`
**After:** G6

## Scope

Both users set `ShowOutline="False"`. Consumer map and risk table first.

## Done when

Tests and Android build pass; phone check of the search bars.
