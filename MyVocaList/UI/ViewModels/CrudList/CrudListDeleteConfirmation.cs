namespace MyVocaList.UI.ViewModels.CrudList;

/// <summary>What <see cref="CrudListDeleteConfirmation{TItem}"/> reads and changes on its owner.</summary>
internal interface ICrudListDeleteHost<TItem>
{
    SheetState ConfirmSheetState { get; set; }
    string ConfirmMessage { get; set; }
    string ConfirmActionText { get; set; }
    string BuildDeleteConfirmMessage(IList<TItem> items);
    Task ExecuteDeleteAsync(IEnumerable<TItem> items);
    void ClearSelection();
}

/// <summary>Asks for confirmation before a CRUD list deletes items, and runs the delete once.</summary>
internal sealed class CrudListDeleteConfirmation<TItem>(ICrudListDeleteHost<TItem> host)
{
    private Func<Task> _pendingConfirmAction;

    /// <summary>Opens the confirm sheet for the items. Does nothing when there are none.</summary>
    public void Request(IList<TItem> items)
    {
        if (items.Count == 0) return;

        host.ConfirmMessage = host.BuildDeleteConfirmMessage(items);
        host.ConfirmActionText = "Delete";
        _pendingConfirmAction = async () =>
        {
            await host.ExecuteDeleteAsync(items);
            host.ClearSelection();
        };
        host.ConfirmSheetState = SheetState.HalfExpanded;
    }

    /// <summary>Closes the sheet and runs the pending delete, if any.</summary>
    public async Task ConfirmAsync()
    {
        var action = _pendingConfirmAction;
        Dismiss();
        if (action != null)
            // Offload the SQLite delete (+ TransactionLogInterceptor JSON work) to the
            // thread pool. Concrete deletes end with a reload; offloading here keeps
            // that reload off the UI thread too.
            await Task.Run(action);
    }

    /// <summary>Closes the sheet and drops the pending delete.</summary>
    public void Dismiss()
    {
        host.ConfirmSheetState = SheetState.Hidden;
        _pendingConfirmAction = null;
    }
}
