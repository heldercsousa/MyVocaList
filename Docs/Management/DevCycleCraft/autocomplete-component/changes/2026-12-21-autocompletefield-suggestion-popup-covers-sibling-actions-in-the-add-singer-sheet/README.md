---
id: autocompletefield-suggestion-popup-covers-sibling-actions-in-the-add-singer-sheet
title: AutocompleteField suggestion popup covers sibling actions in the Add singer sheet
status: 💡 Pending
target: 2026-12-21
parent: autocomplete-component
goal: "When the keyboard is up and suggestions match, the popup opens over the sheet's Cancel button and hides it. Limit the popup height or make it avoid the controls around the field. Governed component: needs a dedicated task, consumer map, per-consumer risk assessment and approval before any edit."
kind: change
---

# AutocompleteField suggestion popup covers sibling actions in the Add singer sheet

When the keyboard is up and suggestions match, the popup opens over the sheet's Cancel button and hides it. Limit the popup height or make it avoid the controls around the field. Governed component: needs a dedicated task, consumer map, per-consumer risk assessment and approval before any edit.

## Note, 2027-01-02

The symptom is gone without changing `AutocompleteField`: queue-management T-068 opens the Add singer sheet at full height, so the menu opens below the field. Checked on the S23 with three matches and the keyboard open. The component itself still opens its menu over nearby controls when there is little room, so Helder decides whether this item stays open.
