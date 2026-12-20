namespace MyVocaList.UI.Pages.Queue;

public partial class QueueLivePage : ContentPage
{
    private readonly QueueLiveViewModel _viewModel;

    public QueueLivePage(QueueLiveViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        // EventName stays empty: the ViewModel does not expose the loaded event name yet.
        await _viewModel.LoadAsync(_viewModel.EventId);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _viewModel.OnLeave();
    }
}
