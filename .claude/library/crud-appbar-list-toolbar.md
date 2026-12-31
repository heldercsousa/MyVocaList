# CRUD Page Design Laws — App Bar, List Layout, FloatingToolbar — laws and variants

## App Bar — Laws and Variants

### Law
Every list page uses `SmallAppBar` as the sole `Shell.TitleView` occupant. Search is a persistent `SearchBar` (MD3 "Search bar", docked) at the top of `CrudListView`: always visible, never replacing the app bar. Pages never place a `SearchBar` themselves; they pass `SearchText` / `SearchPlaceholder` (see `MyVocaList/UI/Pages/Venues/VenuesPage.xaml`). `SearchAppBar` (title-view bar swap) is retired for CRUD list pages.

### Variants — allowed adaptations

| Scenario | Adaptation |
|----------|-----------|
| Extra trailing actions (filter, sort) | `Action2Icon`/`Action2Command` (and `Action3`) on `SmallAppBar` |
| No search on this page | `CrudListView` always shows the search bar — agree the variant with Helder first |
| Complex filter (not text search) | Filter icon on `SmallAppBar` opening a bottom sheet or filter page; **never** a filter form in the app bar |
| Selection count in title | Derived `AppBarTitle` bound to `SmallAppBar.Title`: entity name, or "N selected". Never a separate contextual bar |
| Leading icon (hamburger / back) | Set by `CrudListPageBase` in Shell's native slot; a pushed sub-page overrides it (`SongsViewModel.ApplyAppBarNavigation`) |

### Never
- No custom title-bar `Grid` in `Shell.TitleView` instead of `SmallAppBar`. The multi-select contextual bar (5-column Grid) is retired.
- No `SearchAppBar`, `IsSearchMode`, or TitleView `Grid` + toggle on a CRUD list page.

## List Layout — Laws and Variants

### Law
All list rows use `ListItem`. No card layouts, no custom `Border`-wrapped rows. The list (`SfListView`) is configured inside `CrudListView`; pages supply only `ItemTemplate` and `SelectedItemTemplate` (see `VenuesPage.xaml`).

### Variants — allowed adaptations

| Slot | Options |
|------|---------|
| `LeadingContent` | `ListItemLeadingAvatar` / `ListItemLeadingImage` / `ListItemLeadingMonogram` / omitted — match the entity type |
| `Headline` | Required, always populated |
| `SupportingText` | Optional second line; drives 2/3-line height |
| `Overline` | Optional; sparingly, for category/type labels only |
| `TrailingContent` | `ListItemCheckbox` / `ListItemOverflowButton` / own button with its own `Command` / metadata label / omitted |
| Selection | Owned by `CrudListView` + `CrudListViewModelBase`; pages add no selection or gesture logic |

### Gestures — law (since 2026-11-11, `crud-list-deduplication/changes/2026-11-11-crud-list-selection-gestures/`)
| Mode | Tap item | Long-press item | Tap `ListItemCheckbox` |
|---|---|---|---|
| Browse (0 selected; `SelectionMode=None`) | open edit form | select item → selection mode | select item → selection mode |
| Selection (≥1; `SelectionMode=Multiple`) | toggle item | item actions sheet (modal bottom sheet: Edit / Delete for that item) | toggle item |

The mode switch belongs to `CrudListView`, driven by VM `IsSelectionMode`, never by a page. Back in selection mode clears the selection.

### Never
- No `SwipeContainer` delete. Delete goes through the `FloatingToolbar` (selection) or the item menu / actions sheet (single item).
- No `SelectionMode` or `Tap`/`LongPress` handling in a page.
- No raw `CheckBox`/`SfCheckBox` for row selection — use `ListItemCheckbox` (it toggles on tap and consumes the touch).
- No overflow button in `SelectedItemTemplate` or anywhere in selection mode: MD3 multi-select items "can't have secondary nested actions". In browse mode use `ListItemOverflowButton`; in selection mode, press-and-hold.

## FloatingToolbar — Laws and Variants

> `CrudListView` owns the toolbar, FAB and slot assignments.

### Law
Selection actions use `FloatingToolbar` (MD3: "best used for contextual actions"), centered at the bottom with `Margin="0,0,0,16"`, paired with the FAB (MD3 "Floating toolbar with FAB"). On CRUD list pages it is **visible only in selection mode**; browse mode shows only the FAB. MD3 sets no minimum action count: two actions + FAB is compliant (verified on m3.material.io 2026-11-11).

### Standard slot assignments
| Slot | Action | CanExecute |
|------|--------|-----------|
| Action1 | Select all (toggle; clears when all selected) | Always enabled |
| Action2 | Delete selected | `SelectedCount > 0` |

There is no toolbar Edit action: editing is tap, item menu or item actions sheet.

### Variants — allowed adaptations
Slots 1–5 exist. Extra or different actions (share, archive, export) stay on the same `FloatingToolbar`, never a new component. A list with no page-level actions has no toolbar.

### IsSelected visual feedback
`ActionNIsSelected` is for **toggle** actions only (e.g. `IsAllSelected`); selected is MD3 vibrant "toggle tonal" (`SurfaceContainer` / `OnSurface`). Never wire it to a `CanExecute` property. MD3: "Don't emphasize multiple buttons with bold, primary colors, such as a button and FAB together" — the FAB is the one `Primary` action.

### FAB coexistence
The FAB sits right of the toolbar in one centred row (`CrudListView.xaml`). The list's bottom margin is `88` (max(toolbar 64, FAB 56) + 16 margin + 8 breathing). No separate overlays with margin formulas.
