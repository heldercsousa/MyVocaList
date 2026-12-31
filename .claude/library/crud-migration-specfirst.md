# CRUD Page Design Laws — Page migration checklist + spec-first development

> Index + never-miss rules: `crud-pages.md`.

## Page migration checklist

Use when migrating an existing CRUD list page to `CrudListView` (or building a new one from scratch).

**XAML**
- [ ] Root element is `<pages:CrudListPageBase>` with `xmlns:pages="clr-namespace:MyVocaList.UI.Pages.Base"`
- [ ] `xmlns:views="clr-namespace:MyVocaList.UI.Components"` declared for CrudListView
- [ ] `SafeAreaEdges="Container"` (or `"All"` on pages with text input) present on the root element
- [ ] `Shell.BackButtonBehavior IsVisible="False" IsEnabled="False"` present
- [ ] `Shell.TitleView` contains only `SmallAppBar` (search is the `SearchBar` inside `CrudListView`; see `crud-appbar-list-toolbar.md`)
- [ ] Single `<views:CrudListView>` element as page content — no manual shimmer, list, FloatingToolbar, EmptyState, or BottomSheet in the page XAML
- [ ] All required BindableProperties set (`ItemsSource`, `SelectedItemsSource`, `IsEmptyNoItems`, `EmptyNoItemsIllustration`, `EmptyNoItemsHeadline`, `FabCommand`, `FabDescription`)
- [ ] `ItemTemplate` and `SelectedItemTemplate` slots defined with entity-specific DataTemplates

**Code-behind**
- [ ] Class inherits `CrudListPageBase`
- [ ] `ListViewModel` abstract property implemented (`protected override ICrudListViewModel ListViewModel => _viewModel;`)
- [ ] `ViewModel` public property present for compiled-binding DataTemplates
- [ ] `AttachViewModel()` called from constructor
- [ ] No `OnCollectionViewScrolled`, `OnSelectionChanged`, or `OnConfirmSheetStateChanged` overrides — CrudListView owns these

**ViewModel**
- [ ] Inherits `CrudListViewModelBase<TDto>`
- [ ] All abstract methods implemented: `FetchPageAsync`, `FetchMoreAsync`, `ExecuteDeleteAsync`, `BuildDeleteConfirmMessage`, `NavigateToAddAsync`, `NavigateToEditAsync`, `RaiseEntityEmptyStateProperties`
- [ ] Entity-specific `IsEmptyNoXxx` bool property present (e.g. `IsEmptyNoVenues`) and raised inside `RaiseEntityEmptyStateProperties`
- [ ] `IList SelectedXxxRaw` non-generic wrapper property present for `SelectedItemsSource` binding

**DI**
- [ ] Page and ViewModel both registered as `AddTransient` in `MauiProgram.cs`

## Spec-First Development

Every new CRUD feature has an approved spec before code: `requirements.md` (what), `design.md` (how), `tasks.md` (checkboxed steps) in its feature folder (`CLAUDE.md § Docs/ Folder Layout`; anatomy: `spec-writing-guide.md`). Code that contradicts the spec means one of the two must change.

**Requirement syntax (GEARS):** one behavior per sentence, one sentence per line.
```
When [trigger], the [subject] shall [behavior].
While [state], the [subject] shall [behavior].
If [condition], then the [subject] shall [behavior].
```

### Collaborative workflow — how to start a new CRUD with Claude

Never skip to implementation:
1. `superpowers:brainstorming`: agree data model, UX flows, edge cases, approach.
2. Write `requirements.md`, `design.md`, `tasks.md`; the user approves.
3. `superpowers:writing-plans`: `plan.md`.
4. `superpowers:subagent-driven-development` (or `executing-plans`).
5. `superpowers:requesting-code-review` after each major task or phase.
