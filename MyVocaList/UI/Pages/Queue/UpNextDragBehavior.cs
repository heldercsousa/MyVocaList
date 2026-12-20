using MyVocaList.UI.ViewModels;
using Syncfusion.Maui.ListView;

namespace MyVocaList.UI.Pages.Queue;

/// <summary>
/// Bridges <see cref="SfListView.ItemDragging"/> to <see cref="QueueLiveViewModel"/> (REQ-QUEUE-32).
/// Drives the service from OldIndex/NewIndex on Drop and refuses non-draggable rows with <c>e.Cancel</c>.
/// </summary>
public sealed class UpNextDragBehavior : Behavior<SfListView>
{
    /// <summary>True when the attached list is the Later section (its indexes follow the Next-3 rows).</summary>
    public bool IsLater { get; set; }

    protected override void OnAttachedTo(SfListView bindable)
    {
        base.OnAttachedTo(bindable);
        bindable.ItemDragging += OnItemDragging;
    }

    protected override void OnDetachingFrom(SfListView bindable)
    {
        bindable.ItemDragging -= OnItemDragging;
        base.OnDetachingFrom(bindable);
    }

    private void OnItemDragging(object? sender, ItemDraggingEventArgs e)
    {
        if (sender is not SfListView { BindingContext: QueueLiveViewModel vm }) return;

        switch (e.Action)
        {
            case DragAction.Start when !vm.CanDrag(IsLater, e.OldIndex):
                e.Cancel = true;
                break;
            case DragAction.Drop:
                _ = vm.DropAsync(IsLater, e.OldIndex, e.NewIndex);
                break;
        }
    }
}
