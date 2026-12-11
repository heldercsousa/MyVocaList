# M3 Components — M3 Empty State + Filter Chip

> Section file split from `m3-components.md` on 2026-07-14 (token-scoped reads). Index + never-miss rules: `m3-components.md`.

## M3 Empty State component

| Slot | BindableProperty | Control | Style |
|---|---|---|---|
| Illustration | `Illustration` (string icon name) | `Image` | `EmptyStateIllustration` |
| Headline | `Headline` (string) | `Label` | `EmptyStateHeadline` |
| Supporting text | `SupportingText` (string, optional) | `Label` | `Body.Medium` + `OnSurfaceVariant` |

Usage:
```xml
<states:EmptyState
    Illustration="nightlife_outlined"
    Headline="No items yet"
    IsVisible="{Binding IsEmpty}"
    Margin="32,32,32,80" />
```

Namespace: `xmlns:states="clr-namespace:MyVocaList.UI.Components.States"`

### NavDrawer section header typography fix
- **Was:** `RobotoMedium 14sp` (= Label Large)
- **Correct:** `RobotoMedium 12sp` = Label Medium per MD3 Navigation Drawer spec
- **In code:** `Style="{StaticResource NavDrawerSectionHeader}"` (sets 12sp Medium)

---

## Filter Chip (MD3)

**MD3 reference:** m3.material.io/components/chips/overview — Filter variant
**Component:** `chips:SfChipGroup ChipType="Filter"` (Syncfusion Toolkit). Reference: `MyVocaList/UI/Pages/Artists/ArtistsPage.xaml` + `.xaml.cs` (`OnRoleFilterSelectionChanged` maps the selection to the ViewModel filter). Theme keys: `Resources/Styles/SyncfusionTheme.xaml`. API: Context7 `/syncfusion/maui-toolkit`.

### When to use Filter Chips

- Toggling a list between discrete views or subsets (e.g. Authors / Performers)
- Multiple filter chips can be selected simultaneously (non-exclusive by default)
- Place directly below the TopAppBar / TitleView, above the list content (`CrudListView.FilterContent`)
