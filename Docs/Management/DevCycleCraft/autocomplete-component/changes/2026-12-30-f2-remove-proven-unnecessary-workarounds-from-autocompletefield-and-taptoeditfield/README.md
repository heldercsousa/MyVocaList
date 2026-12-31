---
id: f2-remove-proven-unnecessary-workarounds-from-autocompletefield-and-taptoeditfield
title: F2 Remove proven-unnecessary workarounds from AutocompleteField and TapToEditField
status: 🟡 In Progress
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

## Design (from the F1 findings)

| Workaround | Change |
|---|---|
| Off-screen row measuring (`MeasureRowHeight`, `ToHandler`) | Computed height `max(72, 16 + 40 * fontScale)`, as a pure, unit-tested rule in `AutocompleteFieldLogic` |
| `FindInnerEntry` for read-only and locked | A second Core `SfTextInputLayout` with a read-only `Entry` for the read-only and locked states |
| `ApplyCaretColor` | One Android theme colour in `styles.xml`; the code goes |
| 250 ms timer and visual tree search in `TapToEditField` | An explicit "editing ended" event on `AutocompleteField`, raised once after a pick, clear or blur has settled |
| Keyboard hiding through the inner entry | Keep it only if no public API does the same; explain why in the code |

**Not changed, because F1 proved them necessary:** pick handling in `SelectionChanging` with `e.Cancel`, the Core layout with `ApplyOutline`, and `AutocompleteFilterSf.GetHighlightIndex`.

**Approval:** given in advance by Helder on 2026-12-30.
