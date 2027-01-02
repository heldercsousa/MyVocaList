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

## Consumer map (2026-12-31)

Found with `git grep` and a Python scan of `MyVocaList/**/*.xaml|cs`.

| Consumer | Uses | Risk | Verification |
|---|---|---|---|
| `AddSingerSheet.xaml` | `AutocompleteField` | Code-behind follows the field's `Text`; the sheet could react differently to the new layout. | Type, pick, X, blur on the sheet. |
| `ArtistFormPage.xaml(.cs)` | `AutocompleteField` in `TapToEditField` | Editor state may not close after blur or pick without the timer. | Tap-to-edit in and out, pick, locked look, error. |
| `PersonFormPage.xaml(.cs)` | `AutocompleteField` (no pick lock) | Keyboard may stay open after a pick. | Type, pick, blur, create-mode autofocus. |
| `EventFormPage.xaml` | `AutocompleteField` (Venue) | Row height and locked look. | Type, pick, X, pick again. |
| `SongFormPage.xaml(.cs)` | two `AutocompleteField` in `TapToEditField` (Title, Artist) | Title/Artist may stay in editor state or lose focus after X; read-only state. | Tap-to-edit, pick, X, blur, error, large font. |

> **Spec updated [2026-12-31]:** (1) `TapToEditField` no longer searches the visual tree, so it finds an `InputView`, an `AutocompleteField`, or an `InputView` set as the content of an `SfTextInputLayout`; deeper nesting is not found (no consumer uses it). (2) Outside Android the row height uses font scale 1; the removed measurement followed the platform text size, and iOS is not verified. (3) The read-only `Entry` uses the editor font size without system font scaling, so both states look the same.

> **Spec updated [2027-01-02]:** the menu is at most 180dp high, two and a half rows, through Syncfusion's `MaxDropDownHeight` (default 400dp). Since BUG-105 was fixed, the window shrinks for the keyboard and a 400dp menu covered the Song title and Event venue fields on the phone. The half row shows that the menu scrolls.
