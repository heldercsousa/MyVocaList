using MyVocaList.Domain.Constants;
using MyVocaList.UI.Collections;
using MyVocaList.UI.ViewModels.CrudList;

namespace MyVocaList.UI.ViewModels;

public abstract partial class CrudListViewModelBase<TItem> : ViewModelBase, ICrudListViewModel,
    ICrudListSelectionHost<TItem>, ICrudListDeleteHost<TItem>,
    ICrudListItemActionsHost<TItem>, ICrudListLoadHost<TItem>
{
    private readonly CrudListLoader<TItem> _loader;
    private readonly SearchDebouncer _searchDebouncer;
    private readonly CrudListSelection<TItem> _selection;
    private readonly CrudListDeleteConfirmation<TItem> _deleteConfirmation;
    private readonly CrudListItemActions<TItem> _itemActions;

    /// <summary>True once a load has applied its rows, i.e. the first load completed. Set on the UI thread.</summary>
    protected bool HasCompletedFirstLoad { get; private set; }

    [ObservableProperty] private string _appBarNavigationIcon = "arrow_back_outlined";
    [ObservableProperty] private ICommand _appBarNavigationCommand;

    [ObservableProperty] private bool _isRefreshing;
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private bool _isScrolled;
    [ObservableProperty] private int _selectedCount;
    [ObservableProperty] private SheetState _confirmSheetState = SheetState.Hidden;
    [ObservableProperty] private bool _hasMoreItems = true;
    /// <summary>
    /// True while the list is replacing its rows: first load, later visit, debounced search, filter reload. CrudListView
    /// shows the shimmer in place of the rows until the newest such load applies them (REQ-DLH-05). Pull-to-refresh
    /// and load-more never set it.
    /// </summary>
    [ObservableProperty] private bool _isInitialLoading = true;
    [ObservableProperty] private string _confirmMessage = string.Empty;
    [ObservableProperty] private string _confirmActionText = "Delete";
    [ObservableProperty] private bool _isSelectionMode;
    [ObservableProperty] private SheetState _itemActionsSheetState = SheetState.Hidden;
    [ObservableProperty] private bool _isItemMenuOpen;

    private IReadOnlyList<ItemMenuAction> _itemMenuActions;

    /// <summary>The item the item actions sheet or the item overflow menu acts on; <c>default</c> when both are closed.</summary>
    protected TItem ItemActionsTarget => _itemActions.Target;

    /// <summary>Page-specific overflow menu items. Built once, on first read, by <see cref="BuildItemMenuActions"/>.</summary>
    public IReadOnlyList<ItemMenuAction> ItemMenuActions => _itemMenuActions ??= BuildItemMenuActions();

    /// <summary>Override in a derived ViewModel to add page-specific items between Edit and Delete. Default: none.</summary>
    protected virtual IReadOnlyList<ItemMenuAction> BuildItemMenuActions() => [];

    /// <summary>Typed helper for derived ViewModels: wraps a typed action so it receives the target list item.</summary>
    protected static ItemMenuAction MenuAction(string text, string icon, Func<TItem, Task> execute) =>
        new(text, icon, item => execute((TItem)item));

    private IReadOnlyList<MenuItemModel> _itemMenuItems;

    /// <summary>The item menu entries in display order: Edit, the page-specific actions, Delete. Built once, on first read.</summary>
    public IReadOnlyList<MenuItemModel> ItemMenuItems => _itemMenuItems ??= BuildItemMenuItems();

    private IReadOnlyList<MenuItemModel> BuildItemMenuItems()
    {
        var items = new List<MenuItemModel> { new("Edit", "edit_outlined", EditItemCommand) };
        items.AddRange(ItemMenuActions.Select(a => new MenuItemModel(a.Text, a.Icon, ExecuteItemMenuActionCommand, a)));
        items.Add(new MenuItemModel("Delete", "delete_outlined", DeleteItemCommand));
        return items;
    }

    protected abstract ObservableRangeCollection<TItem> Items { get; }
    protected abstract ObservableRangeCollection<TItem> SelectedItems { get; }

    ObservableRangeCollection<TItem> ICrudListSelectionHost<TItem>.Items => Items;
    ObservableRangeCollection<TItem> ICrudListSelectionHost<TItem>.SelectedItems => SelectedItems;
    void ICrudListSelectionHost<TItem>.RunOnUiThread(Action action) => RunOnUiThread(action);

    string ICrudListDeleteHost<TItem>.BuildDeleteConfirmMessage(IList<TItem> items) => BuildDeleteConfirmMessage(items);
    Task ICrudListDeleteHost<TItem>.ExecuteDeleteAsync(IEnumerable<TItem> items) => ExecuteDeleteAsync(items);
    void ICrudListDeleteHost<TItem>.ClearSelection() => _selection.Clear();

    void ICrudListItemActionsHost<TItem>.NotifyItemCommandsCanExecute()
    {
        EditItemCommand.NotifyCanExecuteChanged();
        DeleteItemCommand.NotifyCanExecuteChanged();
    }

    Task ICrudListItemActionsHost<TItem>.EditFromMenuAsync(TItem item) => EditFromMenuAsync(item);
    void ICrudListItemActionsHost<TItem>.RequestDelete(IList<TItem> items) => _deleteConfirmation.Request(items);

    int ICrudListLoadHost<TItem>.LoadedCount => Items.Count;

    Task<(IEnumerable<TItem> items, int totalCount)> ICrudListLoadHost<TItem>.FetchPageAsync(
        int page, int pageSize, string query, CancellationToken ct) => FetchPageAsync(page, pageSize, query, ct);

    Task<(IEnumerable<TItem> items, int totalCount)> ICrudListLoadHost<TItem>.FetchMoreAsync(
        int page, int pageSize, string query, CancellationToken ct) => FetchMoreAsync(page, pageSize, query, ct);

    void ICrudListLoadHost<TItem>.RunOnUiThread(Action action) => RunOnUiThread(action);

    void ICrudListLoadHost<TItem>.ApplyFirstPage(IReadOnlyList<TItem> rows, bool hasMore, bool endSkeleton)
    {
        Items.ReplaceRange(rows);
        HasMoreItems = hasMore;
        if (SelectedItems.Count > 0)
            _selection.Clear();
        if (endSkeleton)
            IsInitialLoading = false;
        HasCompletedFirstLoad = true;
        NotifyEmptyStates();
    }

    void ICrudListLoadHost<TItem>.AppendPage(IReadOnlyList<TItem> rows, bool hasMore)
    {
        Items.AddRange(rows);
        HasMoreItems = hasMore;
    }

    void ICrudListLoadHost<TItem>.SetInitialLoading(bool value) => IsInitialLoading = value;
    void ICrudListLoadHost<TItem>.SetRefreshing(bool value) => IsRefreshing = value;

    protected abstract Task<(IEnumerable<TItem> items, int totalCount)> FetchPageAsync(
        int page, int pageSize, string query, CancellationToken ct);

    protected abstract Task<(IEnumerable<TItem> items, int totalCount)> FetchMoreAsync(
        int page, int pageSize, string query, CancellationToken ct = default);

    protected abstract Task ExecuteDeleteAsync(IEnumerable<TItem> items);
    protected abstract string BuildDeleteConfirmMessage(IList<TItem> items);
    protected abstract Task NavigateToAddAsync();
    protected abstract Task NavigateToEditAsync(TItem item);
    protected abstract void RaiseEntityEmptyStateProperties();

    public bool IsEmpty => !IsInitialLoading && Items.Count == 0;
    public virtual bool IsEmptyNoResults => IsEmpty && !string.IsNullOrWhiteSpace(SearchText);
    public bool CanDeleteSelected => SelectedCount > 0;
    public bool IsAllSelected => Items.Count > 0 && SelectedCount == Items.Count;

    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand LoadMoreCommand { get; }
    public IRelayCommand DeleteSelectedCommand { get; }
    public IRelayCommand SelectAllCommand { get; }
    public IAsyncRelayCommand ConfirmActionCommand { get; }
    public IRelayCommand DismissConfirmCommand { get; }
    public IAsyncRelayCommand<object> ItemTapCommand { get; }
    public IRelayCommand<object> ItemLongPressCommand { get; }
    public IRelayCommand<object> ToggleItemSelectionCommand { get; }
    public IAsyncRelayCommand EditItemCommand { get; }
    public IRelayCommand DeleteItemCommand { get; }
    public IRelayCommand DismissItemActionsCommand { get; }
    public ICommand OpenItemMenuCommand { get; }
    public ICommand DismissItemMenuCommand { get; }
    public ICommand ExecuteItemMenuActionCommand { get; }

    protected CrudListViewModelBase(ILogger logger)
    {
        _loader = new CrudListLoader<TItem>(this, logger);
        _searchDebouncer = new SearchDebouncer(SearchConstants.AutocompleteDebounceMilliseconds, logger);
        _selection = new CrudListSelection<TItem>(this);
        _deleteConfirmation = new CrudListDeleteConfirmation<TItem>(this);
        _itemActions = new CrudListItemActions<TItem>(this); // before the commands that read ItemActionsTarget
        _appBarNavigationCommand = new Command(() => { });
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        LoadMoreCommand = new RelayCommand(() => _ = _loader.LoadMoreAsync());
        DeleteSelectedCommand = new RelayCommand(() => _deleteConfirmation.Request(SelectedItems.ToList()), () => CanDeleteSelected);
        SelectAllCommand = new RelayCommand(_selection.ToggleAll);
        ConfirmActionCommand = new AsyncRelayCommand(_deleteConfirmation.ConfirmAsync);
        DismissConfirmCommand = new RelayCommand(_deleteConfirmation.Dismiss);
        ItemTapCommand = new AsyncRelayCommand<object>(OnItemTappedAsync);
        ItemLongPressCommand = new RelayCommand<object>(OnItemLongPressed);
        ToggleItemSelectionCommand = new RelayCommand<object>(ToggleItemSelection);
        EditItemCommand = new AsyncRelayCommand(_itemActions.EditAsync, () => ItemActionsTarget is null || CanEditItem(ItemActionsTarget));
        DeleteItemCommand = new RelayCommand(_itemActions.Delete, () => ItemActionsTarget is null || CanDeleteItem(ItemActionsTarget));
        DismissItemActionsCommand = new RelayCommand(_itemActions.Close);
        OpenItemMenuCommand = new RelayCommand<object>(OpenItemMenu);
        DismissItemMenuCommand = new RelayCommand(_itemActions.Close);
        ExecuteItemMenuActionCommand = new AsyncRelayCommand<ItemMenuAction>(_itemActions.ExecuteAsync);
    }

    // TwoWay write-back from the popup (outside tap, own close) and VM-driven closes both land here.
    // Closing always clears the target; Edit/Delete/page actions capture it before closing.
    partial void OnIsItemMenuOpenChanged(bool value)
    {
        if (!value)
            _itemActions.ClearTarget();
    }

    partial void OnSearchTextChanged(string value)
    {
        NotifyEmptyStates();
        _searchDebouncer.Cancel();
        // REQ-DLH-05: the shimmer shows from the keystroke until the newest search applies its rows.
        var generation = _loader.BeginSkeletonLoad();
        _searchDebouncer.Start(ct => _loader.LoadFirstPageAsync(ct, generation));
    }

    partial void OnSelectedCountChanged(int value)
    {
        OnPropertyChanged(nameof(CanDeleteSelected));
        OnPropertyChanged(nameof(IsAllSelected));
        DeleteSelectedCommand.NotifyCanExecuteChanged();
        IsSelectionMode = value > 0;
        OnSelectedCountUpdated(value);
    }

    protected virtual void OnSelectedCountUpdated(int value) { }

    partial void OnIsInitialLoadingChanged(bool value) => NotifyEmptyStates();

    public async Task InitializeAsync()
    {
        // REQ-DLH-05: the first load and every later visit replace the rows, so both show the shimmer until the
        // new rows apply; REQ-DLH-01: the debug-only hold applies to each of them.
        var generation = _loader.BeginSkeletonLoad();
        await Task.Yield();
        await _loader.LoadFirstPageAsync(CancellationToken.None, generation);
    }

    protected async Task RefreshAsync()
    {
        RunOnUiThread(() => IsRefreshing = true);
        await _loader.LoadFirstPageAsync(CancellationToken.None);
        RunOnUiThread(() => IsRefreshing = false);
    }

    // Filter reload: shows the shimmer until its rows apply (REQ-DLH-05). Called on the UI thread.
    protected Task ReloadAsync() => _loader.LoadFirstPageAsync(CancellationToken.None, _loader.BeginSkeletonLoad());

    /// <inheritdoc />
    public void OnSelectionChanged(int count)
    {
        SelectedCount = count;
    }

    /// <inheritdoc />
    public bool HandleBack()
    {
        if (IsItemMenuOpen)
        {
            _itemActions.Close();
            return true;
        }

        if (ItemActionsSheetState != SheetState.Hidden)
        {
            _itemActions.Close();
            return true;
        }

        if (ConfirmSheetState != SheetState.Hidden)
        {
            _deleteConfirmation.Dismiss();
            return true;
        }

        if (IsSelectionMode)
        {
            _selection.Clear();
            return true;
        }

        return false;
    }

    private Task OnItemTappedAsync(object parameter)
    {
        // With the menu open, a tap only dismisses it (no scrim; the tap may reach the row beneath) (REQ-OVFM-15).
        if (IsItemMenuOpen)
        {
            _itemActions.Close();
            return Task.CompletedTask;
        }

        if (IsSelectionMode || parameter is not TItem item)
            return Task.CompletedTask;

        return NavigateToEditAsync(item);
    }

    private void OnItemLongPressed(object parameter)
    {
        // With the menu open, a long-press only dismisses it; it must not start selection (REQ-OVFM-16).
        if (IsItemMenuOpen)
        {
            _itemActions.Close();
            return;
        }

        if (parameter is not TItem item) return;

        if (!IsSelectionMode)
            _selection.Begin(item);
        else
            _itemActions.OpenSheet(item);
    }

    private void ToggleItemSelection(object parameter)
    {
        if (parameter is not TItem item) return;

        _selection.Toggle(item);
    }

    private void OpenItemMenu(object parameter)
    {
        if (IsSelectionMode || parameter is not TItem item) return;

        _itemActions.OpenMenu(item);
    }

    /// <summary>Whether the row menu offers Edit for the item. Default true; override to gate per item.</summary>
    protected virtual bool CanEditItem(TItem item) => true;

    /// <summary>Whether the row menu offers Delete for the item. Default true; override to gate per item.</summary>
    protected virtual bool CanDeleteItem(TItem item) => true;

    /// <summary>Action behind the row menu Edit entry. Defaults to the row-tap navigation.</summary>
    protected virtual Task EditFromMenuAsync(TItem item) => NavigateToEditAsync(item);

    private void NotifyEmptyStates()
    {
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(IsAllSelected));
        RaiseEntityEmptyStateProperties();
    }
}
