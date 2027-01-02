---
id: f3-reduce-outlinedtextfield-to-a-plain-search-input
title: F3 Reduce OutlinedTextField to a plain search input
status: ✅ Done
target: 2026-12-30
section: DevCycleCraft
parent: autocomplete-component
goal: Remove the unused outlined mode, or replace the component if Syncfusion covers the borderless search field.
gate: waits for G6
closed: 2027-01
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

Approval for this shared-component change was given in advance by Helder (2026-12-30).

## Consumer map

Two methods, same result: `git grep -nE "OutlinedTextField|SearchAppBar|SearchBar"` and a Python walk of
`.cs`/`.xaml`/`.csproj`/`.json`/`.xml` files outside `Docs/`, `.claude/`, `bin/`, `obj/`.

| Component | Consumers |
|-----------|-----------|
| `OutlinedTextField` | `AppBars/SearchBar.xaml` (+ `.cs` `ClearSearchFocus`), `AppBars/SearchAppBar.xaml` (+ `.cs` `InnerEntry`) |
| `OutlinedTextFieldSfEntry` | `OutlinedTextField.xaml` only |
| `SearchBar` | `CrudListView.xaml` (+ `.cs` calls `ClearSearchFocus`), used by `VenuesPage`, `PeoplePage`, `ArtistsPage`, `SongsPage`, `QueuePage` |
| `SearchAppBar` | none (no XAML or code instantiates it) |

No test references any of the four.

| Consumer | Risk and check |
|----------|----------------|
| `SearchBar` | Field size or focus drop could change. Check: build; on phone, pill layout, typing, clear button, Search key. |
| `SearchBar.ClearSearchFocus` | It casts `Content` to `Border`; without an update it would silently keep focus. Check: cast updated; on phone, start a selection while the keyboard is open. |
| `SearchAppBar` | Same cast in `InnerEntry`. Unused at run time; check: build. |
| `CrudListView` and its five pages | Inherit the `SearchBar` risk; no source change. Check on phone: search and selection on each page. |

## Result

- Renamed to `SearchInputField` (inner class `SearchInputFieldEntry`).
- Removed the outlined mode (`ShowOutline`, `ApplyOutline`, focus handlers, stroke, corner radius, the `Border`)
  and `IsPassword`, which no consumer set. The `ContentView` now holds the padding (16,0) and minimum height (56dp).
- Kept `Text`, `Placeholder`, `Keyboard`, `ReturnType`, `ReturnCommand`, `Completed`, `ClearButtonVisibility` and
  the native underline removal. `ReturnCommand` and `Completed` have no consumer today; kept as search input API.
- The handler mapping that removes the underline is existing code, moved under the new name, and is still needed.

## Finding for Q1

`SearchAppBar` is used by no page. It was not deleted.

## Emulator check (2026-12-31, merged build 0.3.0-alpha.0.369, Venues list)

Pass: pill shape without underline, placeholder, typing filters the list, X clears, Search key on the keyboard. Selecting a row takes the focus from the field.

**Not caused by F3:** the keyboard stayed open after selecting a row. Fixed in `search-bar-follows-md3-margin-and-colour`.

**Phone check** (S23 over the USB cable, builds 0.3.0-alpha.0.364 and .371, 2027-01-02): pass on all five lists. The X inside the search field is not exposed to screen readers.
