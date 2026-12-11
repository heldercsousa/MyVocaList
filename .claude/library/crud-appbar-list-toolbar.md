# CRUD Page Design Laws — App Bar, List Layout, FloatingToolbar — laws and variants

> Section file split from `crud-pages.md` on 2026-07-14 (token-scoped reads). Index + never-miss rules: `crud-pages.md`.

## App Bar — Laws and Variants

### Law
Every list page uses `SmallAppBar` as the sole `Shell.TitleView` occupant (no search-mode toggle, no wrapper `Grid`). Search is a persistent `SearchBar` (MD3 "Search bar", standalone/docked) docked at Row 0 of `CrudListView` — always visible, never replacing the app bar. `SearchAppBar` (Shell.TitleView bar-swap) is retired for CRUD list pages; no page XAML uses it (checked 2026-12-11).

### Standard configuration
Reference: `MyVocaList/UI/Pages/Venues/VenuesPage.xaml`. `CrudListView` owns the `SearchBar` internally and receives `SearchText`/`SearchPlaceholder`; pages never place a `SearchBar` element directly.

### Variants — allowed adaptations

| Scenario | Adaptation |
|----------|-----------|
| Additional trailing actions (e.g. filter, sort) | Add `Action2Icon`/`Action2Command` (and `Action3` if needed) to `SmallAppBar` |
| No search on this page | `CrudListView` always shows the search bar — agree the variant with Helder first |
| Complex filter (not simple text search) | Keep `SmallAppBar` with a filter icon that opens a bottom sheet or navigates to a filter page; **do not** embed a filter form in the app bar |
| Selection count in title | `AppBarTitle` derived property — "EntityName" when 0 selected, "N selected" when N ≥ 1. Always via `SmallAppBar.Title` binding, never a separate contextual bar. |
| Root tab page (no back button) | Omit `NavigationIcon` on `SmallAppBar` |
| Secondary page (has back) | Set `NavigationIcon="arrow_back_outlined"` + `NavigationCommand` |

### Never
- Do not build a custom title bar Grid in `Shell.TitleView` as a replacement for `SmallAppBar`. The old multi-select contextual bar pattern (5-column Grid) is retired.
- Do not add `SearchAppBar`, `IsSearchMode`, or a TitleView `Grid`+toggle to a CRUD list page. Search is the persistent `SearchBar` inside `CrudListView` — see the Law above.

---

## List Layout — Laws and Variants

### Law
All list rows use the `ListItem` component. No card layouts, no custom `Border`-wrapped rows. The list container is the `SfListView` inside `CrudListView` (configuration lives there; pages supply only `ItemTemplate` and `SelectedItemTemplate` — see `VenuesPage.xaml`).

### Variants — allowed adaptations

| Slot | Options | Notes |
|------|---------|-------|
| `LeadingContent` | `ListItemLeadingIcon` / `ListItemLeadingAvatar` / `ListItemLeadingImage` / omitted | Pick the M3 preset that matches the entity type |
| `Headline` | Any string binding | Required — always populated |
| `SupportingText` | Optional — add when a second line of info helps the user | Drives 2-line or 3-line list item height |
| `Overline` | Optional — label above headline | Use sparingly; reserved for category/type labels |
| `TrailingContent` (or `LeadingContent`) | `ListItemCheckbox` (MD3 trailing selection control) / independent action button / metadata label / omitted | Multi-action: use a button with its own `Command` |
| Selection | Owned by `CrudListView` + `CrudListViewModelBase` (see Gestures below) | Pages add no selection or gesture logic |

### Gestures — law (since 2026-11-11, `crud-list-deduplication/changes/2026-11-11-crud-list-selection-gestures/`)
| Mode | Tap item | Long-press item | Tap `ListItemCheckbox` |
|---|---|---|---|
| Browse (0 selected; `SelectionMode=None`) | open edit form | select item → selection mode | select item → selection mode |
| Selection (≥1; `SelectionMode=Multiple`) | toggle item | item actions sheet (modal bottom sheet: Edit / Delete for that item) | toggle item |

The mode switch is a `CrudListView` concern driven by VM `IsSelectionMode`, never a page concern. Back in selection mode clears the selection (`HandleBack()`).

### Never
- Do not wrap list rows in `SwipeContainer` for delete. Delete is through the `FloatingToolbar` (selection) or the item actions sheet (single item).
- Do not set `SelectionMode` or handle `Tap`/`LongPress` in a page — `CrudListView` owns them.
- Do not use a raw `CheckBox`/`SfCheckBox` as the row selection control — use `ListItemCheckbox` (it toggles on tap and consumes the touch).
- Do not add a per-row overflow/menu button for item actions — MD3 multi-select list items "can't have secondary nested actions"; use the item actions sheet (press-and-hold).

---

## FloatingToolbar — Laws and Variants

> `CrudListView` owns the toolbar and FAB; the slot assignments below are set there.

### Law
Every list page that has selection actions uses `FloatingToolbar` (MD3: "best used for contextual actions"), centered at the bottom with `Margin="0,0,0,16"` and paired with the FAB (MD3 "Floating toolbar with FAB"). On CRUD list pages the toolbar is **visible only in selection mode** (`IsVisible="{Binding IsSelectionMode}"`); in browse mode only the FAB shows. MD3 sets no minimum action count — two actions + FAB is compliant (verified on m3.material.io 2026-11-11).

### Standard slot assignments (Venues reference)
| Slot | Action | CanExecute |
|------|--------|-----------|
| Action1 | Select all (toggle; clears when all selected) | Always enabled |
| Action2 | Delete selected | `SelectedCount > 0` |

Editing is tap-to-edit (browse mode) or the item actions sheet (selection mode) — there is no toolbar Edit action.

### Variants — allowed adaptations

| Scenario | Adaptation |
|----------|-----------|
| Different actions | Assign the slots that make sense for the entity. Slots 1–5 are available. |
| No edit (e.g. participation log) | Omit Edit slot; use remaining slots for other actions |
| Extra actions (share, archive, export) | Add Action4 / Action5 — still `FloatingToolbar`, same component |
| Read-only list | Omit `FloatingToolbar` entirely if there are no page-level actions |
| Select All not needed | Replace slot 1 with the most common action for this entity |

### IsSelected visual feedback
`ActionNIsSelected` is for **toggle** actions only (e.g. `Action1IsSelected="{Binding IsAllSelected}"`); its selected state is MD3 vibrant "toggle tonal" (`SurfaceContainer` / `OnSurface`). Never wire it to a `CanExecute` property — enablement comes from `CanExecute`, and MD3 says "Don't emphasize multiple buttons with bold, primary colors, such as a button and FAB together" (the FAB is the one `Primary` action).

### FAB coexistence
The FAB sits to the right of `FloatingToolbar` in one centred row (`CrudListView.xaml`, bottom of the list area). The list's bottom margin is `88` (max(toolbar 64, FAB 56) + 16 margin + 8 breathing). Do NOT use separate overlays with margin formulas.

---
