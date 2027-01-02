using System.Collections;
using System.Collections.Specialized;

namespace MyVocaList.UI.Components.Lists.CrudList;

/// <summary>What <see cref="ListSelectionMirror"/> reads and calls on its owner.</summary>
internal interface IListSelectionMirrorHost
{
    /// <summary>The list's own selected items (SfListView.SelectedItems, which is get-only).</summary>
    IList ListSelection { get; }

    /// <summary>Whether the list is in a selection mode other than None.</summary>
    bool IsSelecting { get; }

    /// <summary>Runs <paramref name="action"/> inline on the UI thread, or dispatches it there from a background thread.</summary>
    void RunOnView(Action action);

    /// <summary>Reports the list's selected count, always through a dispatched action.</summary>
    void ReportSelectedCount();
}

/// <summary>Keeps the list's selected items and the ViewModel's selected-items collection equal.</summary>
internal sealed class ListSelectionMirror(IListSelectionMirrorHost host)
{
    /// <summary>The selected-items collection of the ViewModel, mirrored into the list's selection.</summary>
    private IList _source;

    /// <summary>Re-entrancy guard for the two-way SelectedItems mirror.</summary>
    private bool _isSyncing;

    /// <summary>Follows <paramref name="source"/> instead of the previous collection, and copies it into the list.</summary>
    public void Observe(IList source)
    {
        if (_source is INotifyCollectionChanged previous)
            previous.CollectionChanged -= OnSourceCollectionChanged;

        _source = source;

        if (_source is INotifyCollectionChanged observed)
            observed.CollectionChanged += OnSourceCollectionChanged;

        SyncFromSource();
    }

    /// <summary>Replaces the list's selected items with the ViewModel's selected items (only in selection mode).</summary>
    public void SyncFromSource()
    {
        var target = host.ListSelection;
        if (target == null)
            return;

        RunGuarded(() =>
        {
            target.Clear();

            if (!host.IsSelecting || _source == null)
                return;

            foreach (var item in _source)
                target.Add(item);
        });
    }

    /// <summary>Runs <paramref name="action"/> without letting the selection changes it causes be mirrored.</summary>
    public void RunGuarded(Action action)
    {
        _isSyncing = true;
        try
        {
            action();
        }
        finally
        {
            _isSyncing = false;
        }
    }

    /// <summary>
    /// The list selection changed by a user tap in selection mode: apply it to the ViewModel collection, then report
    /// the count.
    /// </summary>
    public void ApplyUserChange(IList removed, IList added)
    {
        if (_isSyncing)
            return;

        var source = _source;
        if (source != null)
        {
            RunGuarded(() =>
            {
                foreach (var item in removed)
                    source.Remove(item);

                foreach (var item in added)
                {
                    if (!source.Contains(item))
                        source.Add(item);
                }
            });
        }

        host.ReportSelectedCount();
    }

    /// <summary>ViewModel selection changed (tap on a checkbox, select all, clear): mirror it into the list.</summary>
    private void OnSourceCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (_isSyncing)
            return;

        host.RunOnView(SyncFromSource);
    }
}
