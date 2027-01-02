namespace MyVocaList.UI.ViewModels.CrudList;

/// <summary>What <see cref="CrudListItemActions{TItem}"/> reads and changes on its owner.</summary>
internal interface ICrudListItemActionsHost<TItem>
{
    SheetState ItemActionsSheetState { get; set; }
    bool IsItemMenuOpen { get; set; }
    void NotifyItemCommandsCanExecute();
    Task EditFromMenuAsync(TItem item);
    void RequestDelete(IList<TItem> items);
}

/// <summary>Holds the item the actions sheet or the row menu acts on, and opens, closes and runs both.</summary>
internal sealed class CrudListItemActions<TItem>(ICrudListItemActionsHost<TItem> host)
{
    /// <summary>The item being acted on; <c>default</c> when the sheet and the menu are both closed.</summary>
    public TItem Target { get; private set; }

    /// <summary>Opens the item actions sheet for the item.</summary>
    public void OpenSheet(TItem item)
    {
        Target = item;
        host.ItemActionsSheetState = SheetState.HalfExpanded;
    }

    /// <summary>Opens the row menu for the item.</summary>
    public void OpenMenu(TItem item)
    {
        Target = item;
        host.NotifyItemCommandsCanExecute();
        host.IsItemMenuOpen = true;
    }

    /// <summary>Closes the sheet and the menu and drops the target.</summary>
    public void Close()
    {
        host.ItemActionsSheetState = SheetState.Hidden;
        host.IsItemMenuOpen = false;
        Target = default;
    }

    /// <summary>Drops the target when the menu closed without <see cref="Close"/>.</summary>
    public void ClearTarget() => Target = default;

    /// <summary>Closes, then edits the item that was targeted.</summary>
    public async Task EditAsync()
    {
        var target = Target;
        Close();
        if (target is not null)
            await host.EditFromMenuAsync(target);
    }

    /// <summary>Closes, then asks to delete the item that was targeted.</summary>
    public void Delete()
    {
        var target = Target;
        Close();
        if (target is not null)
            host.RequestDelete([target]);
    }

    /// <summary>Closes, then runs a page-specific menu action on the item that was targeted.</summary>
    public async Task ExecuteAsync(ItemMenuAction action)
    {
        var target = Target;
        Close();
        if (target is not null && action is not null)
            await action.Execute(target);
    }
}
