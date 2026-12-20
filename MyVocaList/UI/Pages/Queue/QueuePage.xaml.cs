using MyVocaList.Contracts.DTOs.List;

namespace MyVocaList.UI.Pages.Queue;

public partial class QueuePage : CrudListPageBase
{
    private readonly QueueViewModel _viewModel;

    /// <summary>Exposed for compiled bindings inside DataTemplates.</summary>
    public QueueViewModel ViewModel => _viewModel;

    protected override ICrudListViewModel ListViewModel => _viewModel;

    public QueuePage(QueueViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
        AttachViewModel();
    }

    // Edit goes through EditEventAsync, not the base EditItemCommand (which opens the live screen).
    private async void OnEditClicked(object? sender, EventArgs e)
    {
        if (sender is BindableObject { BindingContext: EventListItemDto item } && QueueViewModel.IsEditVisible(item))
            await _viewModel.EditEventAsync(item);
    }

    // Delete reuses the base confirmation sheet: the menu command sets the target, DeleteItemCommand requests it.
    private void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (sender is not BindableObject { BindingContext: EventListItemDto item } || !QueueViewModel.IsDeleteVisible(item))
            return;
        _viewModel.OpenItemMenuCommand.Execute(item);
        _viewModel.DeleteItemCommand.Execute(null);
    }
}
