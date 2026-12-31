# Findings — F1: Syncfusion autocomplete without workarounds — 2026-12-30

## Context

Can `AutocompleteField` drop its workarounds and use the Syncfusion controls as they are?

Versions: Syncfusion.Maui.Inputs and Syncfusion.Maui.Core 35.2.12, Syncfusion.Maui.Toolkit 1.0.12, net10.0-android. Device: AVD `queue_4gb_api36`.

## What was tried

- Throwaway variants on a scratch page set as the root page, built with `dotnet build ... -t:Run`. The scratch page was not inside the app shell and rendered on a light background, so colours seen there are not the app's colours.
- A throwaway Android `styles.xml` (Q5).
- Decompiling the package assemblies to explain the observed behaviour.
- The Syncfusion MCP (`sf-maui-mcp`) answered 403 ("A Virtual Network is configured for this resource"), so no Syncfusion online documentation was consulted.

All spike code was discarded.

## What was learned

| Q | Short answer | Recommendation | Seen on device |
|---|--------------|----------------|----------------|
| Q1 | Re-pick works after clear. After a partial edit it raises `SelectionChanging` but not `SelectionChanged` | Keep the pick handling in `SelectionChanging` | Yes |
| Q2 | No. The Toolkit layout does not work with `SfAutocomplete` | Keep the Core layout | Yes |
| Q3 | `max(72, 16 + 40 * fontScale)` covers every measured row | Replace off-screen measuring | Yes |
| Q4 | A separate read-only `Entry` in the same kind of layout works | Replace `FindInnerEntry` | Yes, except TalkBack speech |
| Q5 | Untinted caret is `colorAccent`; `colorControlActivated` changes it | Replace `ApplyCaretColor` with a theme item | Yes |
| Q6 | Yes. An "editing ended" event can be raised without a timer | Replace the timer and the tree search | Partly (prototype) |
| Q7 | Yes, still needed | Keep | Yes |

## Q1 — Native selection (BUG-061)

**Answer.**

- After the text is cleared (X or emptied), the same option can be picked again. `SelectionChanging` and `SelectionChanged` are both raised.
- After a partial edit (text "Man", `SelectedItem` still Mango), picking Mango again raises `SelectionChanging` only. `SelectionChanged` is not raised. The text is restored.
- Setting `SelectedItem = null` still empties the text. Emptying the text also sets `SelectedItem` to null.

**Evidence.**

- Device log for each case above.
- The X also raises `SelectionChanging` (then `SelectionChanged` with a null item).
- A native pick closes the list and then focuses the field again, so the keyboard stays open.
- Decompiled code: the tap handler raises `SelectionChanging` and then assigns `SelectedItem`; assigning the same value raises nothing.

**Recommendation: keep** handling the pick in `SelectionChanging`. Removing `e.Cancel` and relying on `SelectionChanged` would bring BUG-061 back in the partial-edit case. Whether `e.Cancel` itself can go, while the pick stays in `SelectionChanging`, was not tested with the app's side effects (lock, `SelectCommand`).

**Risk.** `SelectionChanging` is also raised by the X, so a handler must ignore a null item.

## Q2 — Toolkit `SfTextInputLayout` around the suite `SfAutocomplete`

**Answer.** It accepts it as content but does not integrate with it.

**Evidence.**

- The hint never floats. It overlaps the placeholder, typed text, preset text and a programmatically set item, even while focused.
- No focused state is shown. The autocomplete keeps its own underline and clear button.
- The error state does show the error text and an error-coloured bottom line.
- A Toolkit layout around a plain `Entry` behaved correctly on the same page.
- Decompiled code: the suite autocomplete's internal hooks only recognise a `Syncfusion.Maui.Core.SfTextInputLayout` parent.
- Theme keys: the Toolkit layout does read them (hint and container colours came from the theme). The app's implicit style sets a fixed hint `TextColor`, which takes priority over the hint theme key. Layouts created in code on the scratch page rendered Filled, although the app's implicit style says Outlined.

**Recommendation: keep** the Core layout. `ApplyOutline` cannot be removed by switching layouts.

**Open.** Whether the Core layout could rely on theme keys alone, without `ApplyOutline`, was not tested.

## Q3 — Row height

**Answer.** A computed height is enough: `max(72, 16 + 40 * fontScale)`, giving 72, 72 and 96 dp at font scale 1.0, 1.3 and 2.0.

**Evidence.** Natural heights of the real item template, in dp:

| Row shape | 1.0 | 1.3 | 2.0 |
|-----------|-----|-----|-----|
| No leading, no supporting text | 37.5 | 43.3 | 53.5 |
| No leading, supporting text | 56.4 | 68.7 | 88.4 |
| Avatar, no supporting text | 56 | 56 | 56 |
| Avatar, supporting text | 56.4 | 68.7 | 88.4 |
| Image | 72 | 72 | 72 (88.4 with supporting text) |

Trailing text does not change the height. A taller height (104 dp) was checked in an open list at scale 2.0 without clipping. The exact 96 dp value was not rendered; it is above the largest measured row (88.4).

**Recommendation: replace** the height cache and `MeasureRowHeight` with the formula. The scale is `Android.Content.Res.Resources.Configuration.FontScale`; recompute when it changes. A single constant would have to be at least 89 dp, which wastes space at 1.0.

**Risk.** Non-linear font scaling on newer Android versions, device fonts and scales above 2.0 were not tested. The formula assumes titles stay at one line. Short rows get taller than today (72 instead of 56 or less).

## Q4 — Locked state without `FindInnerEntry`

**Answer.** Show our own read-only `Entry` in a second Core layout while locked, and hide the editable one.

**Evidence.**

| Variant | Result |
|---------|--------|
| `InputTransparent` on the whole `SfAutocomplete`, unfocus on `Focused` | Failed: a tap still focused it and the keyboard stayed open |
| Core layout + read-only `Entry` + trailing X | Passed: normal look, no keyboard on tap or long press, no caret, X works |
| Core layout + `Label` | Failed: the hint does not float and overlaps the value |
| Toolkit layout + read-only `Entry` | Rendered correctly (Filled style) |

For the passing variant the accessibility tree shows the value on an `EditText` (`focusable=false`) and the X as a separate focusable element with description "Clear B". **TalkBack speech is UNVERIFIED**: TalkBack was not turned on.

**Recommendation: replace** `FindInnerEntry` and `SetInputReadOnly` with the second layout.

**Risk.** Two layouts must stay visually identical. `TapToEditField` takes the first `InputView` descendant and would pick this `Entry` (Q6 removes that search). Because the `Entry` is not focusable, keyboard or switch navigation may skip the value. Check TalkBack by ear before shipping.

## Q5 — Caret colour

**Answer.** With no tint, the caret and underline use `colorAccent` (#2B0B98, dark indigo). The Android theme can change it app-wide.

**Evidence.** Adding this item in `Platforms/Android/Resources/values/styles.xml` turned the plain `Entry` underline and the autocomplete caret green. The autocomplete's own underline stayed indigo.

```xml
<style name="Maui.MainTheme" parent="Maui.MainTheme.Base">
  <item name="colorControlActivated">#00C000</item>
</style>
```

**Recommendation: replace** `ApplyCaretColor` with this item, set to the Primary colour (#FFB1C0). Changing `colorAccent` in `colors.xml` may also work; it was not tested.

**Risk.** It affects every input and other activated controls in the app. Selection handles were not checked. The colour is fixed in XML and would not follow a runtime theme change.

## Q6 — "Editing ended" event instead of the 250 ms timer

**Answer.** Yes. Rule tested: on `Unfocused`, and when `IsDropDownOpen` becomes false, wait one dispatcher turn; if the editor is neither focused nor open, editing has ended.

**Evidence.** Prototype on the real `AutocompleteField`, subscribed from the scratch page:

| Scenario | Observed |
|----------|----------|
| Pick a row | Ended, raised twice (both triggers), locked, value correct |
| Blur to another field with the list open | Ended, raised twice |
| Blur with the list closed | Ended once |
| X while editing | Not raised (correct, the field stays focused) |
| X on a locked field | Field cleared and focused; not raised (correct) |
| App sent to background | No events at all |

**Recommendation: replace** the timer and the `InputView` search with an `EditingEnded` event on `AutocompleteField`. Keep an "editing" flag set on `Focused` and cleared when the event is raised, so it fires once. `TapToEditField` then only listens to that event.

**Risk.** Not tested: a slow real search, scrolling a long list, rotation, and the full path through `TapToEditField` (`FocusEditor` after a tap on the text). `TapToEditField` is shared, so the change needs the component governance gates.

## Q7 — Is `GetHighlightIndex` still needed with `TextSearchMode="Contains"`?

**Answer.** Yes, for the pre-selected first row. Auto-append did not happen with `Contains`, with or without the override.

**Evidence.**

- Default behaviour highlights the first row. Typing "an" and pressing Enter raised `SelectionChanging`, which the current field would treat as a pick.
- With `NoHighlight`, no row is highlighted and Enter raises nothing.
- Even with `NoHighlight`, typing the first match's exact text and pressing Enter sets `SelectedItem` through `SelectionChanged`, without `SelectionChanging`.

**Recommendation: keep** `AutocompleteFilterSf.GetHighlightIndex` returning `NoHighlight`.

**Risk.** The exact-text case bypasses the pick handling today: the item is selected but the field does not lock and `SelectCommand` does not run. This is likely a gap in the current field; it was seen on the scratch page, not on a product page.

## Constraints discovered

- The suite `SfAutocomplete` integrates only with `Syncfusion.Maui.Core.SfTextInputLayout`.
- `SfAutocomplete.InputTransparent` does not stop focus on the inner input.
- `SelectionChanged` is not a reliable pick signal.

## Recommendation

A follow-up change can remove the row measuring (Q3), `FindInnerEntry` (Q4), `ApplyCaretColor` (Q5) and the blur timer with its tree search (Q6). Keep the Core layout (Q2), the pick handling in `SelectionChanging` (Q1) and the no-highlight filter behaviour (Q7).

## Open questions

- Does TalkBack announce the locked value well (Q4)?
- Can the Core layout drop `ApplyOutline` and use theme keys only (Q2)?
- Should the exact-text auto-selection count as a pick (Q7)?
