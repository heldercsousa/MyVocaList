# CRUD Page Design Laws — CrudListView — the standard list shell

> Section file split from `crud-pages.md` on 2026-07-14 (token-scoped reads). Index + never-miss rules: `crud-pages.md`.

> **Loading pattern (mandatory, Helder 2026-11-17):** a list ViewModel derives from `CrudListViewModelBase<TItem>` and never hand-rolls loading, threading or the shimmer — `code-style-reference.md § Loading Pattern — Lists and Data Loads`.

## CrudListView — The Standard List Shell

All CRUD list pages **must** use `CrudListView` (`MyVocaList/UI/Components/CrudListView.xaml`) as the page body. A page is a thin shell: a `Shell.TitleView` with `SmallAppBar`, plus one `<views:CrudListView>` with entity-specific `DataTemplate`s.

**The code is the reference — read it, do not copy samples from guidelines:**

| Need | Read |
|---|---|
| Page XAML skeleton (title view, sheet hosting, item templates) | `MyVocaList/UI/Pages/Venues/VenuesPage.xaml` |
| BindableProperties and their defaults | `MyVocaList/UI/Components/CrudListView.xaml.cs` |
| What the shell renders (search bar, list, skeleton, empty states, toolbar, FAB, sheets) | `MyVocaList/UI/Components/CrudListView.xaml` |
| ViewModel contract | `MyVocaList/UI/ViewModels/ICrudListViewModel.cs` |

### What CrudListView provides (do not reproduce in page XAML)

The persistent `SearchBar`, the Syncfusion list inside pull-to-refresh, the loading skeleton, both empty states, `FloatingToolbar` + FAB, the confirm sheet, the item actions sheet, the overflow menu, selection mode and the gestures (law: `crud-appbar-list-toolbar.md § Gestures`).

### BindableProperties

**Why `IsEmptyNoItems` is a BindableProperty but `IsEmptyNoResults` is not:** `IsEmptyNoResults` is named identically in all ViewModels and is part of `ICrudListViewModel`, so CrudListView binds to it directly via BindingContext. `IsEmptyNoItems` is named differently per VM (`IsEmptyNoVenues`, `IsEmptyNoArtists`, etc.) and therefore must be passed from the page.

CrudListView subscribes to `BindingContextChanged`, casts to `ICrudListViewModel`, and subscribes to `PropertyChanged` to drive `confirmSheet.Show()` / `confirmSheet.Close()`.

**Use `CrudListViewModelBase<TItem>` as the base class** (`MyVocaList/UI/ViewModels/CrudListViewModelBase.cs`). It implements all members above plus pagination, search debounce, and confirm-sheet logic. Concrete VMs override the abstract methods: `FetchPageAsync`, `FetchMoreAsync`, `ExecuteDeleteAsync`, `BuildDeleteConfirmMessage`, `NavigateToAddAsync`, `NavigateToEditAsync`, and `RaiseEntityEmptyStateProperties`.

### CrudListPageBase — what it does

`CrudListPageBase` is the required base class for all CRUD list pages.

> **Pattern intent (documented pattern, NOT a governed component):** `CrudListPageBase` — together with `CrudListView` and `CrudListViewModelBase<T>` — is the standard pattern for **List pages in general**, not only entity/CRUD-member lists. Its purpose is to cut duplication, reduce error risk, and keep every List page behaving identically (leading-icon behavior, hardware back, shimmer, confirm sheet, pagination). Deliberate **exceptions** exist and more may appear — e.g. the Autocomplete component's in-sheet / full-screen result list is not a "List page" in this sense and does not inherit this base. This base class is intentionally kept as a **documented pattern rather than a governed component** (it is not on the `component-safety-gate.md` governed list): changes still go through normal spec + review and must update every List-page consumer consistently, but they do not require the four-gate component-change ceremony.

**Provided by CrudListPageBase (do not re-implement in pages):**
- `OnAppearing()` — calls `ListViewModel.InitializeAsync()`
- `OnBackButtonPressed()` — dismiss confirm sheet → close search → default Shell back
- `AttachViewModel()` — call from the constructor to subscribe `ListViewModel.PropertyChanged`
- `OnCollectionViewScrolled` / `OnSelectionChanged` / `OnConfirmSheetStateChanged` — protected event handlers (not wired from page code-behind; CrudListView handles these internally)

The `[Obsolete]` events `ConfirmSheetStateRequired` and `SelectionItemsWireUpRequired` were deleted in Step 7e. Do not reference them.

### Optional slot: FilterContent

For a filter row above the list (see `ArtistsPage.xaml`), set `<views:CrudListView.FilterContent>` to any `View`. When it is `null` (default) the filter row has no height.

Item tap is the ViewModel's `ItemTapCommand` (`ICrudListViewModel`); the former `ItemTapCommand` BindableProperty was removed 2026-11-11.

---
