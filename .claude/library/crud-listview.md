# CRUD Page Design Laws — CrudListView — the standard list shell

> **Loading pattern (mandatory, Helder 2026-11-17):** a list ViewModel derives from `CrudListViewModelBase<TItem>` and never hand-rolls loading, threading or the shimmer — `code-style-reference.md § Loading Pattern — Lists and Data Loads`.

## CrudListView — The Standard List Shell

All CRUD list pages **must** use `CrudListView` as the page body. A page is a thin shell: `Shell.TitleView` with `SmallAppBar`, plus one `<views:CrudListView>` with entity-specific `DataTemplate`s.

**The code is the reference — do not copy samples from guidelines:**

| Need | Read |
|---|---|
| Page XAML skeleton (title view, item templates, a page-level sheet) | `MyVocaList/UI/Pages/Venues/VenuesPage.xaml` |
| BindableProperties and their defaults | `MyVocaList/UI/Components/CrudListView.xaml.cs` |
| What the shell renders | `MyVocaList/UI/Components/CrudListView.xaml`; its loading placeholder, the contents of its two sheets and the selection sync with the Syncfusion list are in `Lists/CrudList/` |
| ViewModel contract and base class | `MyVocaList/UI/ViewModels/ICrudListViewModel.cs`, `CrudListViewModelBase.cs`; its jobs (loading, search delay, selection, delete confirmation, item actions) are in `CrudList/` |

### What CrudListView provides (do not reproduce in page XAML)

Persistent `SearchBar`, Syncfusion list with pull-to-refresh, loading skeleton, both empty states, `FloatingToolbar` + FAB, confirm sheet, item actions sheet, overflow menu, selection mode and gestures (law: `crud-appbar-list-toolbar.md § Gestures`).

### BindableProperties

`IsEmptyNoResults` has the same name in every ViewModel and is on `ICrudListViewModel`, so `CrudListView` binds it itself. `IsEmptyNoItems` is named per ViewModel (`IsEmptyNoVenues`, …), so the page must pass it.

### CrudListPageBase — what it does

Required base class for all CRUD list pages (`MyVocaList/UI/Pages/Base/CrudListPageBase.cs`).

> **Pattern intent:** `CrudListPageBase`, `CrudListView` and `CrudListViewModelBase<T>` are the standard for **List pages in general**, not only CRUD entity lists: less duplication, less error, identical behaviour (leading icon, hardware back, shimmer, confirm sheet, pagination). Deliberate **exceptions** exist (e.g. the Autocomplete result list is not a "List page"). This base class is a **documented pattern, not a governed component**: changes go through normal spec + review and must update every List-page consumer consistently, without the four-gate ceremony.

It provides (do not re-implement in pages): `OnAppearing` → `InitializeAsync()`; hardware back → `HandleBack()`, then Shell default; the Shell-native leading icon. Call `AttachViewModel()` from the constructor.

### Optional slot: FilterContent

A filter row above the list: set `<views:CrudListView.FilterContent>` (see `MyVocaList/UI/Pages/Artists/ArtistsPage.xaml`). `null` (default) takes no height.

Item tap is the ViewModel's `ItemTapCommand`, not a page BindableProperty.
