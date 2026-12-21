namespace MyVocaList.UI.ViewModels;

/// <summary>End event confirmation state and actions (REQ-QUEUE-09, 46). Business rules stay in <see cref="IEventService"/>.</summary>
public partial class QueueLiveViewModel
{
    private IAsyncRelayCommand? _confirmEndEventCommand;
    private IRelayCommand? _cancelEndEventCommand;

    /// <summary>True while the End event confirmation sheet is shown; the page hosts the sheet on it.</summary>
    [ObservableProperty] private bool _isEndEventSheetOpen;

    public IAsyncRelayCommand ConfirmEndEventCommand => _confirmEndEventCommand ??= new AsyncRelayCommand(ConfirmEndEventAsync);
    public IRelayCommand CancelEndEventCommand => _cancelEndEventCommand ??= new RelayCommand(() => IsEndEventSheetOpen = false);

    partial void OnEndEventRequested() => IsEndEventSheetOpen = true;

    private async Task ConfirmEndEventAsync()
    {
        IsEndEventSheetOpen = false;
        var (success, message, _) = await _eventService.FinishAsync(EventId);
        if (!success) ShowFeedback(message);
        else _undoService.Clear(EventId); // REQ-QUEUE-40: nothing is undoable once the event is Finished
        await RefreshAsync();
    }
}
