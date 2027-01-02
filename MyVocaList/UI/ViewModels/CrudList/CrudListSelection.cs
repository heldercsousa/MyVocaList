using MyVocaList.UI.Collections;

namespace MyVocaList.UI.ViewModels.CrudList;

/// <summary>What <see cref="CrudListSelection{TItem}"/> reads and changes on its owner.</summary>
internal interface ICrudListSelectionHost<TItem>
{
    ObservableRangeCollection<TItem> Items { get; }
    ObservableRangeCollection<TItem> SelectedItems { get; }
    bool IsAllSelected { get; }
    bool IsSelectionMode { get; set; }
    int SelectedCount { get; set; }
    void RunOnUiThread(Action action);
}

/// <summary>Begins, toggles and clears the selection of a CRUD list.</summary>
internal sealed class CrudListSelection<TItem>(ICrudListSelectionHost<TItem> host)
{
    /// <summary>Enters selection mode with the item as the only selected one.</summary>
    public void Begin(TItem item)
    {
        // Set first so the view switches selection to Multiple before the item is added.
        host.IsSelectionMode = true;
        host.RunOnUiThread(() =>
        {
            host.SelectedItems.ReplaceRange([item]);
            host.SelectedCount = 1;
        });
    }

    /// <summary>Adds or removes the item; begins a selection when none is active.</summary>
    public void Toggle(TItem item)
    {
        if (!host.IsSelectionMode)
        {
            Begin(item);
            return;
        }

        host.RunOnUiThread(() =>
        {
            if (!host.SelectedItems.Remove(item))
                host.SelectedItems.Add(item);
            host.SelectedCount = host.SelectedItems.Count;
        });
    }

    /// <summary>Selects every loaded row, or clears when they are all selected already.</summary>
    public void ToggleAll()
    {
        if (host.IsAllSelected)
        {
            Clear();
            return;
        }
        if (host.Items.Count == 0) return;
        host.RunOnUiThread(() =>
        {
            host.SelectedItems.ReplaceRange([.. host.Items]);
            host.SelectedCount = host.Items.Count;
        });
    }

    /// <summary>Removes every item from the selection.</summary>
    public void Clear()
    {
        host.RunOnUiThread(() =>
        {
            host.SelectedItems.ClearRange();
            host.SelectedCount = 0;
        });
    }
}
