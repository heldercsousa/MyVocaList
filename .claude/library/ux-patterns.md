# UX Patterns

## Touch Targets

Interactive controls are at least 48×48dp: `SfIconButton` in `MyVocaList/Resources/Styles/MaterialStyles.xaml`. The FAB style there is 56×56, corner radius 16.

## Form Validation Timing (pointer)

See `dialogs-validation.md § Form Validation Standard`.

## Form Action Buttons — intentionally different, do not "unify"

- Full-screen add/edit form: labeled `Save` `ToolbarItem` in the top app bar; back dismisses (`crud-form-page.md § Save/Cancel placement`).
- Bottom sheet or modal form: labeled `Cancel` + `Save` buttons (no app bar or back button to carry them).
- Labeled toolbar actions (`Content="Select all"`) are acceptable only when the icon meaning is ambiguous.

## Multi-Select Mode Behavior

Implemented in `MyVocaList/UI/ViewModels/CrudListViewModelBase.cs`; do not re-implement it per page.

- **Enter:** long press pre-selects the item. No haptic code: MD3 gives haptic guidance only for watches and XR.
- **Tap in multi-select:** `CrudListView` handles selection; do NOT toggle again in the tap handler.
- **Tap in normal mode:** opens the detail/edit page.
- **Select All when all are selected:** deselects all but **stays in multi-select mode**.
- **Exit:** Cancel, or the count drops to 0 through a selection event (suppress exit when clearing in code).

## Empty State Positioning

Empty, error and loading placeholders are vertically centered, never `VerticalOptions="Start"`: `MyVocaList/UI/Components/States/EmptyState.xaml`.

## Autocomplete — docked menu, no customisation (Helder ruling 2026-11-11)

**Rule:** every autocomplete uses the shared `UI/Components/TextFields/AutocompleteField` (Syncfusion `SfAutocomplete`)
with its docked menu below the field, on every window size. Use what the control offers; do not add customisation
that needs complex code or time.

- **No full-screen Search View on phones.**
- **No create-new / `Add "<typed text>"` row.** Unpicked text is handled by the consumer on Save (ACF ruling Q1; the
  Song form creates artists automatically at Save).
- **No "no results" / "Not found" row and no loading indicator.** The menu opens only when there are options
  (REQ-ACF-31). A slow third-party search (e.g. the song title search) shows its options when the response arrives.
- Behaviour (debounce, minimum length, pick, X, blur, keyboard) is owned by the component, never by a page.
  Spec: `Docs/Management/DevCycleCraft/autocomplete-component/changes/2026-09-24-shared-autocomplete-field-pick-lock-via-x-centralised-behaviour/`.

MD3 terminology: the docked menu maps to MD3 *Menus — filtering* / exposed dropdown (m3.material.io/components/menus).

## Badge / Chip Pattern (event count)

Informational badges show the count, not a yes/no flag. Count in the EF Core projection (`v.Events.Count()`, `Infra/Repository/VenueRepository.cs`), not in a separate DB column.
