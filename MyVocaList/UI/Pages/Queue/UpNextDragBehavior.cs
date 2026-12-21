using MyVocaList.UI.ViewModels;
using Syncfusion.Maui.ListView;

namespace MyVocaList.UI.Pages.Queue;

/// <summary>
/// Bridges <see cref="SfListView.ItemDragging"/> to <see cref="QueueLiveViewModel"/> (REQ-QUEUE-32).
/// Drives the service from OldIndex/NewIndex on Drop and refuses non-draggable rows with <c>e.Cancel</c>.
/// </summary>
public sealed class UpNextDragBehavior : Behavior<SfListView>
{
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
            case DragAction.Start when !vm.CanDrag(e.OldIndex):
                e.Cancel = true;
                break;
            case DragAction.Drop:
                _ = vm.DropAsync(e.OldIndex, e.NewIndex);
                break;
        }
    }
}
