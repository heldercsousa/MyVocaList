using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.UI.Services;

namespace MyVocaList.UI.ViewModels;

/// <summary>ViewModel for the Add / Edit Event form. Null event id = create mode (REQ-QUEUE-02, 02a, 50).</summary>
[QueryProperty(nameof(EventIdRaw), "eventId")]
public partial class EventFormViewModel : ViewModelBase
{
    private readonly IEventService _eventService;
    private readonly INavigationService _navigation;
    private readonly ILogger<EventFormViewModel> _logger;

    public EventFormViewModel(IEventService eventService, INavigationService navigation, ILogger<EventFormViewModel> logger)
    {
        _eventService = eventService;
        _navigation = navigation;
        _logger = logger;
        SaveCommand = new AsyncRelayCommand(SaveAsync, () => !IsBusy);
        CancelCommand = new AsyncRelayCommand(() => _navigation.GoToAsync(".."));
    }

    /// <summary>The two selectable modes (REQ-QUEUE-50), in display order.</summary>
    public IReadOnlyList<QueueMode> ModeOptions { get; } = [QueueMode.MechanicalKaraoke, QueueMode.Bandoke];

    public IAsyncRelayCommand SaveCommand { get; }
    public IAsyncRelayCommand CancelCommand { get; }

    // Shell passes query parameters as strings.
    public string EventIdRaw { set => EventId = int.TryParse(value, out var id) ? id : null; }

    [ObservableProperty] private int? _eventId;
    [ObservableProperty] private string _eventName = string.Empty;
    [ObservableProperty] private int? _venueId;
    [ObservableProperty] private DateTime _scheduledStart;
    [ObservableProperty] private DateTime _scheduledEnd;
    [ObservableProperty] private QueueMode? _mode;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _nameErrorText = string.Empty;
    [ObservableProperty] private string _venueErrorText = string.Empty;
    [ObservableProperty] private string _scheduleErrorText = string.Empty;
    [ObservableProperty] private string _modeErrorText = string.Empty;
    [ObservableProperty] private string _feedbackText = string.Empty;

    public bool IsEditMode => EventId.HasValue;
    public string PageTitle => IsEditMode ? "Edit Event" : "New Event";

    partial void OnIsBusyChanged(bool value) => SaveCommand.NotifyCanExecuteChanged();
    partial void OnEventIdChanged(int? value) => OnPropertyChanged(nameof(IsEditMode));

    /// <summary>Edit mode: prefills the form from the stored event.</summary>
    public async Task LoadAsync()
    {
        if (EventId is not { } id) return;
        var (success, message, entity) = await _eventService.GetAsync(id);
        if (!success || entity is null)
        {
            FeedbackText = string.IsNullOrEmpty(message) ? "Event not found" : message;
            return;
        }

        EventName = entity.Name;
        VenueId = entity.VenueId;
        ScheduledStart = entity.ScheduledStartTime ?? default;
        ScheduledEnd = entity.ScheduledEndTime ?? default;
        Mode = entity.Mode;
    }

    private async Task SaveAsync()
    {
        if (IsBusy) return;
        ClearErrors();

        // REQ-QUEUE-50: mode is required; the service never sees an unset mode.
        if (Mode is not { } mode)
        {
            ModeErrorText = "Select a mode";
            return;
        }

        IsBusy = true;
        try
        {
            var input = new EventInput(EventName?.Trim() ?? string.Empty, VenueId ?? 0, ScheduledStart, ScheduledEnd, mode);
            var (success, message, _) = EventId is { } id
                ? await _eventService.UpdateAsync(id, input)
                : await _eventService.CreateAsync(input);
            if (!success)
            {
                ShowFailure(message);
                return;
            }

            await _navigation.GoToAsync("..");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Saving the event failed");
            FeedbackText = "Could not save the event";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ClearErrors()
    {
        NameErrorText = VenueErrorText = ScheduleErrorText = ModeErrorText = FeedbackText = string.Empty;
    }

    // The service returns one message; the field it belongs to is read from the message the service owns.
    private void ShowFailure(string message)
    {
        if (message.StartsWith("Name ", StringComparison.Ordinal)) NameErrorText = message;
        else if (message.StartsWith("Select a venue", StringComparison.Ordinal)) VenueErrorText = message;
        else if (message.StartsWith("Start and end", StringComparison.Ordinal)
                 || message.StartsWith("End must", StringComparison.Ordinal)) ScheduleErrorText = message;
        else if (message.StartsWith("Select a mode", StringComparison.Ordinal)) ModeErrorText = message;
        else FeedbackText = message;
    }
}
