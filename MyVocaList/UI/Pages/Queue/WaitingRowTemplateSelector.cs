using MyVocaList.Domain.ReadModels;
using MyVocaList.UI.ViewModels;

namespace MyVocaList.UI.Pages.Queue;

/// <summary>
/// Picks the row look in the single Waiting list: Next-3 look for the first rows, Later look after them,
/// and the Later look with a "Later" divider for the first Later row (REQ-QUEUE-13, 32).
/// </summary>
public sealed class WaitingRowTemplateSelector : DataTemplateSelector
{
    public DataTemplate? NextTemplate { get; set; }
    public DataTemplate? LaterTemplate { get; set; }
    public DataTemplate? FirstLaterTemplate { get; set; }

    protected override DataTemplate? OnSelectTemplate(object item, BindableObject container)
    {
        if (item is not QueueEntryView entry || container.BindingContext is not QueueLiveViewModel vm)
            return NextTemplate;
        if (vm.IsNextRow(entry)) return NextTemplate;
        return vm.IsFirstLaterRow(entry) ? FirstLaterTemplate : LaterTemplate;
    }
}
