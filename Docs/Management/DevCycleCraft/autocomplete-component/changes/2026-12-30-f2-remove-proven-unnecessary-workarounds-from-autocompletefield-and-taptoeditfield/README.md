---
id: f2-remove-proven-unnecessary-workarounds-from-autocompletefield-and-taptoeditfield
title: F2 Remove proven-unnecessary workarounds from AutocompleteField and TapToEditField
status: 💡 Pending
target: 2026-12-30
section: DevCycleCraft
parent: autocomplete-component
goal: Simplify both shared fields with what the spike proves, without changing their behaviour.
gate: waits for F1
kind: change
---

# F2 Remove proven-unnecessary workarounds from AutocompleteField and TapToEditField

Rule, source table and findings: `Docs/Management/DevCycleCraft/guidelines-live-sources/README.md`.

**Owns:** `AutocompleteField*`, `TapToEditField*` and their tests
**After:** F1

## Scope

Governed components: consumer map and risk table first. Replace the 250 ms timer with an explicit "editing ended" event. Behaviour in the existing spec must not change.

## Done when

Full test suite and Android build pass; phone check of Song, Artist, Person and Event forms and Add singer.
