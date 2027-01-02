---
id: screen-reader-labels-for-input-fields-and-row-checkboxes
title: Screen reader labels for input fields and row checkboxes
status: 💡 Pending
target: 2027-01-02
parent: autocomplete-component
goal: Every clear button, dropdown and row checkbox announces what it does and for which row or field.
kind: change
---

# Screen reader labels for input fields and row checkboxes

Source: phone check on the S23, builds 0.3.0-alpha.0.364 and .371, screen reader off (`Docs/DevEnv/device-debug-log.md`). Nothing is fixed yet.

## Problems (read from the screen data, not heard with TalkBack)

1. The visible X in the suggestion fields is exposed only as "_ClearButtonView". The readable label sits on an element of zero size.
2. The X in the search bar is not exposed at all.
3. Row checkboxes do not say which row they belong to.
4. The Birth month and day dropdowns, and one unnamed button, have no label.
5. The globe icon on Songs rows has no label.
6. A suggestion field reads its hint and control type as one word ("Enter song titleAutocomplete").

Items 1, 2 and 6 come from Syncfusion controls: look for a built-in setting first. Shared components need the four gates.
