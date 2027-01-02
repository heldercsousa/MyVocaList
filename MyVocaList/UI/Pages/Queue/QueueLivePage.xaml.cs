using System.Windows.Input;

namespace MyVocaList.UI.Pages.Queue;

public partial class QueueLivePage : ContentPage
{
    private readonly QueueLiveViewModel _viewModel;

    public QueueLivePage(QueueLiveViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        RebuildEventMenu();
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(QueueLiveViewModel.IsPauseVisible)
            or nameof(QueueLiveViewModel.IsResumeVisible)
            or nameof(QueueLiveViewModel.IsEndEventVisible))
        {
            MainThread.BeginInvokeOnMainThread(RebuildEventMenu);
        }
    }

    // Top app bar overflow menu: Pause while Started, Resume while Paused, End event while Started or Paused (REQ-QUEUE-17b).
    private void RebuildEventMenu()
    {
        ToolbarItems.Clear();
        if (_viewModel.IsPauseVisible) AddMenuItem("Pause", _viewModel.PauseCommand);
        if (_viewModel.IsResumeVisible) AddMenuItem("Resume", _viewModel.ResumeCommand);
        if (_viewModel.IsEndEventVisible) AddMenuItem("End event", _viewModel.EndEventCommand);
    }

    private void AddMenuItem(string text, ICommand command) =>
        ToolbarItems.Add(new ToolbarItem { Text = text, Order = ToolbarItemOrder.Secondary, Command = command });

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        // EventName stays empty: the ViewModel does not expose the loaded event name yet.
        await _viewModel.LoadAsync(_viewModel.EventId);
    }

    protected override bool OnBackButtonPressed()
        => _viewModel.HandleBack() || base.OnBackButtonPressed();

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _viewModel.OnLeave();
    }
}
