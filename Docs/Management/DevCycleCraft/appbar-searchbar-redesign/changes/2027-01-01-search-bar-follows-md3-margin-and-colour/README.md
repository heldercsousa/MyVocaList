---
id: search-bar-follows-md3-margin-and-colour
title: Search bar follows MD3 margin and colour
status: ✅ Done
target: 2027-01-01
parent: appbar-searchbar-redesign
goal: Search bar uses MD3 surface container high and 24dp margin, 12dp when focused.
closed: 2027-01
kind: change
---

# Search bar follows MD3 margin and colour

Helder, 2027-01-01: "About the decisions, always follow MD3 recommended patterns." This is the approval for this governed-component change. It replaces the colour and margin of REQ-SEARCHBAR-02; the rest of that requirement stands.

## MD3 evidence

- Colour: "Search bars use the surface container high color role" (m3.material.io/components/search/guidelines).
- Margins: "Unfocused: 24dp", "Focused: 12dp" (same page, contained style).
- Same page: "Avoid using a surface container high color on a surface container background". Our list pages use `Surface`, so this is met.

## Acceptance criteria

- **AC-1:** The search bar container is `SurfaceContainerHigh`, both at rest and when the list is scrolled.
- **AC-2:** The horizontal margin is 24dp, and 12dp while the input has focus. It returns to 24dp when focus is lost. No animation.
- **AC-3:** Height, pill shape, vertical margin, icon, text, clear button and filtering do not change.
- **AC-4:** When a selection starts, or the keyboard's Search key is pressed, the field loses focus **and the keyboard closes**. Found on the phone (2027-01-02): the keyboard stayed open and covered the selection toolbar. Uses MAUI's `HideSoftInputAsync`.

`IsElevated` no longer changes the colour of this bar. The bindable property stays, because `AppBarBase` and `CrudListView` still use it.

## Consumers and risk

Consumers: Venues, People, Artists, Songs and Queue (events) list pages, all through `CrudListView`.

| Consumer | What could break | Verification |
|---|---|---|
| Venues, People, Artists, Songs, Queue | The bar becomes narrower and no longer lines up with the filter chips or the rows | Screenshot of each page, at rest and focused |
| All five | The width change on focus closes the keyboard or loses the text | Type, clear, and press Search on the phone |

**Files owned:** `UI/Components/AppBars/SearchBar.xaml`, `SearchBar.xaml.cs`

## Result

Pass on the phone (S23 over the USB cable, builds 0.3.0-alpha.0.364 and .371, 2027-01-02): colour and margins on all five lists; selection start and the Search key close the keyboard, and the text and filter stay. Android build 0 errors, 2,798 tests passed (none covers this component).

**Open, minor:** on Artists the filter chips start at 18dp, the bar at 24dp.
