namespace MyVocaList.UI.Pages.Queue;

public partial class EventFormPage : ContentPage
{
    private readonly EventFormViewModel _viewModel;
    private static readonly string[] ModeLabels = ["Mechanical Karaoke", "Bandokê"];

    private bool _syncingMode;

    public EventFormPage(EventFormViewModel viewModel)
    {
        InitializeComponent();
        // BUG-106: SfSegmentedControl dereferences its Parent when ItemsSource is set, and the XAML loader
        // applies a property-element ItemsSource before the control is attached; set it only once attached.
        modeSegments.ItemsSource = ModeLabels;
        _viewModel = viewModel;
        BindingContext = viewModel;
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(EventFormViewModel.Mode))
                SyncModeToControl();
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
        SyncModeToControl();
    }

    private void SyncModeToControl()
    {
        var index = _viewModel.Mode is { } mode ? _viewModel.ModeOptions.ToList().IndexOf(mode) : -1;
        if (modeSegments.SelectedIndex == index)
            return;
        _syncingMode = true;
        modeSegments.SelectedIndex = index;
        _syncingMode = false;
    }

    private void OnModeSelectionChanged(object? sender, EventArgs e)
    {
        var index = modeSegments.SelectedIndex ?? -1;
        if (_syncingMode || index < 0 || index >= _viewModel.ModeOptions.Count)
            return;
        _viewModel.Mode = _viewModel.ModeOptions[index];
    }

    private void OnStartClicked(object? sender, EventArgs e) => Open(startPicker, _viewModel.ScheduledStart);
    private void OnEndClicked(object? sender, EventArgs e) => Open(endPicker, _viewModel.ScheduledEnd);

    private static void Open(Syncfusion.Maui.Toolkit.Picker.SfDateTimePicker picker, DateTime current)
    {
        picker.SelectedDate = current == default ? DateTime.Now : current;
        picker.IsOpen = true;
    }

    private void OnStartPicked(object? sender, EventArgs e)
    {
        if (startPicker.SelectedDate is { } value)
            _viewModel.ScheduledStart = value;
    }

    private void OnEndPicked(object? sender, EventArgs e)
    {
        if (endPicker.SelectedDate is { } value)
            _viewModel.ScheduledEnd = value;
    }
}
