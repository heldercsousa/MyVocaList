namespace MyVocaList.UI.Pages.Queue;

public partial class QueuePerformancePage : ContentPage
{
    private readonly QueuePerformanceViewModel _viewModel;

    public QueuePerformancePage(QueuePerformanceViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _viewModel.OnLeave();
    }
}
