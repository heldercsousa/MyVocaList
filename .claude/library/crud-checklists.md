# CRUD Page Design Laws — ViewModel + Code-Behind checklists (list page)

## ViewModel Checklist (list page)

Derive from `CrudListViewModelBase<TItem>`; it implements `ICrudListViewModel` (paging, search, selection, gestures, sheets, confirm, back). Follow `MyVocaList/UI/ViewModels/VenuesViewModel.cs`. The author supplies:

- `ObservableRangeCollection<TDto>` collections returned by `Items` / `SelectedItems`, plus a non-generic `IList` `…Raw` wrapper of the selection for the page binding.
- The abstract methods (fetch, delete, confirm message, navigation, empty-state notifications).
- `AppBarTitle` (entity name or "N selected"), raised from `OnSelectedCountUpdated`.
- `IsEmptyNo<Entity>` (no records) and the `IsEmptyNoResults` override (search found nothing), both raised in `RaiseEntityEmptyStateProperties`.

## Code-Behind Checklist (list page)

Follow `MyVocaList/UI/Pages/Venues/VenuesPage.xaml.cs`:

- Derive from `CrudListPageBase`; override `ListViewModel`.
- Expose a public `ViewModel` property for compiled bindings inside `DataTemplate`s.
- Constructor: `InitializeComponent()`, set `BindingContext`, call `AttachViewModel()`.
- No scroll, selection or confirm-sheet handlers: `CrudListView` owns them.
- Override `OnAppearing` / `OnBackButtonPressed` only to add page logic on top, calling the base.
