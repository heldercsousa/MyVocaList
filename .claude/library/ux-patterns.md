# UX Patterns

## Touch Targets

All interactive controls must be at least **48×48dp** (WCAG 2.5.5 / MD3).

```xml
<ImageButton Style="{StaticResource SfIconButton}" WidthRequest="48" HeightRequest="48" />
```

Icon-only FABs use 56×56 with CornerRadius=16 (MD3 standard FAB shape).

## Form Validation Timing (pointer)

Form-field validation timing follows the **Form Validation Standard** in `dialogs-validation.md § Form
Validation Standard` — validate on blur (dirty fields), keystroke-on-error to clear immediately, Save as the
safety net. Two IxD refinements (Nielsen heuristics) apply:

- **Do not fire a blur error on a pristine field** the user only tabbed through without editing (error
  prevention, H5) — validate on blur only once the field is dirty, or on Save. Firing on untouched fields is
  the "impatient teacher" anti-pattern.
- **Async guidance/availability checks** (username, duplicate name) must show a **pending status indicator**
  while in flight (visibility of system status, H1), and every error message must be **specific and
  actionable** — say what is wrong and how to fix it, never a bare "Invalid" (help users recover, H9).

The standard itself is single-sourced in `dialogs-validation.md`; this is a pointer.

## ~~MD3 Contextual Action Bar (Multi-Select Mode)~~ — RETIRED

> **This pattern is retired as of the Venues MD3 rebuild (2026-03-29).**
> The 5-column Grid contextual bar in `Shell.TitleView` is replaced by:
> - `SmallAppBar.Title` binding showing "N selected" (no separate contextual bar needed)
> - `FloatingToolbar` for page-level actions (Select All / Edit / Delete)
>
> See `crud-pages.md` for the current pattern.

## Form Action Buttons vs Toolbar Action Icons

These are intentionally different — do not "unify" them:

| Context | Pattern | Reason |
|---------|---------|--------|
| Full-screen add/edit form | Labeled `Save` `ToolbarItem` in the top app bar; back dismisses (`crud-form-page.md § Save/Cancel placement`) | User needs label clarity when entering data |
| Form in a bottom sheet or modal | Labeled buttons — `Cancel` + `Save` | No app bar or back button to carry them |
| Contextual action bar (multi-select) | Icon-only buttons (48×48) | Space is constrained; actions are reversible/confirmable |

Both are correct per MD3. Labeled toolbar actions (`Content="Select all"`) are acceptable
only when icon meaning is ambiguous.

## Multi-Select Mode Behavior

- **Enter**: Long press on an item → `EnterMultiSelectMode(item)` → item is pre-selected → haptic feedback
- **Tap in multi-select**: `CrudListView` handles selection — do NOT double-toggle in `OnItemTapped`
- **Tap in normal mode**: Navigate to detail/edit page
- **Select All toggle**: If all selected → deselect all but **remain in multi-select mode** (do not exit)
- **Exit**: Cancel button or selection count drops to 0 via selection event (suppress exit when programmatically clearing)

Implementation: `CrudListViewModelBase` — do not re-implement it per page.

## Empty State Positioning

Empty state containers must be **vertically centered**, not top-aligned:

```xml
<VerticalStackLayout VerticalOptions="Center"
                     HorizontalOptions="Center"
                     Spacing="8" Margin="32">
    <!-- icon, heading, subtitle -->
</VerticalStackLayout>
```

Never use `VerticalOptions="Start"` for empty/error/loading placeholder states.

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

Use `Border` + `Label` for informational badges. Show count, not just a binary flag:

```xml
<Border IsVisible="{Binding HasEvents}"
        BackgroundColor="{StaticResource SecondaryContainer}"
        StrokeThickness="0"
        StrokeShape="RoundRectangle 12"
        Padding="8,4">
    <Label Text="{Binding EventCount, StringFormat='{0} events'}"
           FontFamily="RobotoMedium" FontSize="11"
           TextColor="{StaticResource OnSecondaryContainer}"
           VerticalOptions="Center" />
</Border>
```

`HasEvents` is a derived property (`EventCount > 0`) on the DTO — not a separate DB column.
The repository counts via `v.Events.Count()` in the EF Core projection (translated to SQL COUNT).
