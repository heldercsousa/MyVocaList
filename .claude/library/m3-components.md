# M3 Components — our decisions, deviations and traps

Values live in the XAML and `MaterialStyles.xaml` files named below. MD3 guidance comes from the Rule 6 source (`workflow.md`). Paths are under `MyVocaList/`.

## All components

- **Syncfusion first.** This file lists what we built custom. Before a new component or style, check the Toolkit, then the suite (`syncfusion-patterns.md`).
- **Style keys must exist.** Grep `MaterialStyles.xaml` / `MaterialColors.xaml` before writing a `StaticResource`; add a missing style in the same commit or earlier. A missing key crashes at runtime, not at build.
- BottomSheet Label/Button styles go in `MaterialStyles.xaml`, near the bottom-sheet action styles.
- **Never name a text BindableProperty `Body`.** In MD3 anatomy, body is a structural slot. Use `SupportingText`.
- Slot names: `Headline`, `SupportingText`, `Overline`, `Illustration`, `LeadingContent`, `TrailingContent`.
- Type scale: use the `StyleClass` entries in `Resources/Styles/MaterialStyles.xaml`.
- Color tokens: the MD3 name without the `color` prefix (`colorOnSurface` → `OnSurface`); values in `Resources/Styles/MaterialColors.xaml`.

## App bars and search

Files: `UI/Components/AppBars/` (`AppBarBase`, `SmallAppBar`, `SearchAppBar`, `SearchBar`).

### Shared base class

- **Trap (CS0263):** a subclass of `AppBarBase` must use `<appbars:AppBarBase>` as its XAML root, not `<ContentView>`. See `SmallAppBar.xaml`.
- `AppBarBase` owns the shared BindableProperties, with `typeof(AppBarBase)` as `declaringType`. Subclass-only properties use the subclass type.

### SearchAppBar (replaces the app bar)

- **Retired for CRUD list pages** (2026-07-19): `crud-appbar-list-toolbar.md § App Bar — Laws and Variants`.
- Kept for picker pages (`SongPickerPage`, `ArtistPickerPage`, `QueueSongPickerPage`, `YouTubeSearchPage`) until their migration. No page referenced the component on 2026-12-30.
- The leading icon is `arrow_back_outlined` as soon as the bar shows, never `search_outlined`. Back clears and dismisses search; it does not navigate. The field takes focus on show. See `SearchAppBar.xaml.cs`.
- The search-to-back icon change on focus is only for persistent inline search bars, never for the bar swap.

### SearchBar (persistent, inside page content)

- Sits in Row 0 of `CrudListView` and never replaces `Shell.TitleView`. No back arrow, `BackCommand` or auto-focus (REQ-SEARCHBAR-03). Governed component: `component-safety-gate.md`.
- **Deviation, no recorded reason (Helder to decide):** MD3 search bar margin is 24dp unfocused and 12dp focused (m3.material.io/components/search/specs). `SearchBar.xaml` uses 16dp horizontal, 8dp vertical, in both states. Its color is `SurfaceContainerLow`; MD3 lists surface container high for the bar.

### Autocomplete

`AutocompleteField` (Syncfusion `SfAutocomplete`): see **`ux-patterns.md § Autocomplete — docked menu, no customisation`**.

## Lists

`SfListView` rows use `UI/Components/Lists/ListItem.xaml` (+ `.xaml.cs`). Slot styles, padding and heights are there. Overline uses `Label.Small`, which is Medium weight in `MaterialStyles.xaml`.

- **3-line:** set `SupportingMaxLines="2"`. Leading, text and trailing then top-align with an 8dp top margin (`ListItem.xaml.cs`).
- `IsInteractive="False"` for display-only rows (embedded section headers, info rows).
- **Multi-action row:** same `ListItem`; put `ListItemOverflowButton` or an `ImageButton` with its own `Command` in `TrailingContent`.
- **Leading presets:** `ListItemLeadingIcon`, `ListItemLeadingAvatar`, `ListItemLeadingImage`, `ListItemLeadingMonogram`.
- Row templates: `UI/Pages/Venues/VenuesPage.xaml`, `UI/Pages/Artists/ArtistsPage.xaml`.

### Selection checkbox placement (our rule)

| Row | Checkbox slot |
|---|---|
| Text only, or with a leading element and no trailing action | `TrailingContent` |
| With an independent trailing action button | `LeadingContent`; drop the leading icon to avoid crowding |

### Traps

- `ColumnSpacing` applies even to invisible `Auto` columns. Space slots with `Margin`.
- `IsSelected` changes only the row background. The consumer must also update `ListItemCheckbox`.
- Inside a `DataTemplate`, bind a trailing action through `Source={x:Reference page}` (compiled binding issue).

## Floating toolbar

`UI/Components/Toolbars/FloatingToolbar.xaml` (+ `.xaml.cs`): sizes, colors and slot properties. It is an M3 Expressive component; "vibrant" is the official term for its color scheme.

- **Deviation:** `SecondaryContainer` / `OnSecondaryContainer` instead of MD3 vibrant `PrimaryContainer` / `OnPrimaryContainer`, chosen for contrast in the former indigo theme. Not re-checked since the palette changed to "Karaoke Neon" (2026-06-10).
- **Selected (amended 2026-11-11):** MD3 toggle tonal (`SurfaceContainer` / `OnSurface`), not `Primary`. The paired FAB is the only `Primary` action ("Emphasize one action at a time").
- No shadow: tint conveys elevation in dark mode.
- No scroll animation: it adds jitter and race risk for little benefit.
- Component limit: 5 slots. Every `ActionNDescription` is mandatory (TalkBack label).
- **Use** for contextual page actions, such as CRUD selection actions. CRUD lists show it only in selection mode.
- **Do not use** for a single action (use a FAB), navigation (Shell flyout), or up to 3 actions that fit the `SmallAppBar` trailing slots.
- Full-screen CRUD forms save through a Shell `ToolbarItem`: `crud-pages.md § Save/Cancel placement (full-screen forms)`.
- **Page layout:** see `UI/Components/CrudListView.xaml`. The FAB sits right of the toolbar in one centered `HorizontalStackLayout`, and the list reserves bottom margin for them. **Never** use independent overlays for FAB and toolbar (retired).
- **Why custom:** .NET MAUI `ToolbarItem` only adds to the Shell top bar. Syncfusion documents `SfToolbar` and `SfOverlayToolbar`; their fit is not assessed yet (item Q1).
- **Bottom app bar:** MD3 no longer recommends it; the docked toolbar replaces it (m3.material.io/components/toolbars/specs).

## Empty state

`UI/Components/States/EmptyState.xaml`: `Illustration`, `Headline`, optional `SupportingText`. The consumer sets `IsVisible` and `Margin`; see `CrudListView.xaml`.

## Filter chips

Use `SfChipGroup ChipType="Filter"` to switch a list between subsets. Place it above the list, below the app bar (`CrudListView.FilterContent`). Example: `UI/Pages/Artists/ArtistsPage.xaml` + `.xaml.cs`. Theme keys: `Resources/Styles/SyncfusionTheme.xaml`.

## Navigation drawer

Section headers use `NavDrawerSectionHeader` (MD3 Label Medium, not Label Large). Example: `AppShell.xaml`.
