using MyVocaList.Contracts.Enums;
using MyVocaList.UI.Collections;
using MyVocaList.UI.Services;

namespace MyVocaList.UI.ViewModels;

/// <summary>
/// ViewModel for the Queue events list (REQ-QUEUE-01): newest first, shimmer load through the CRUD list base.
/// Rules (Edit while Created, Delete for Created with no entries) are re-checked by the service; this only renders them.
/// </summary>
public partial class QueueViewModel : CrudListViewModelBase<EventListItemDto>
{
    private readonly IEventService _eventService;
    private readonly INavigationService _navigation;

    /// <summary>Service message shown after a refused delete (REQ-QUEUE-04d); empty when there is none.</summary>
    [ObservableProperty] private string _feedbackMessage = string.Empty;

    public QueueViewModel(
        IEventService eventService,
        INavigationService navigation,
        ILogger<QueueViewModel> logger) : base(logger)
    {
        _eventService = eventService;
        _navigation = navigation;

        Events = [];
        SelectedEvents = [];
        AddEventCommand = new AsyncRelayCommand(NavigateToAddAsync);
    }

    public ObservableRangeCollection<EventListItemDto> Events { get; }
    public ObservableRangeCollection<EventListItemDto> SelectedEvents { get; }

    public IAsyncRelayCommand AddEventCommand { get; }

    public string AppBarTitle => SelectedCount == 0 ? "Queue" : $"{SelectedCount} selected";

    protected override void OnSelectedCountUpdated(int value)
        => OnPropertyChanged(nameof(AppBarTitle));

    public bool IsEmptyNoEvents => IsEmpty && string.IsNullOrWhiteSpace(SearchText);
    public override bool IsEmptyNoResults => IsEmpty && !string.IsNullOrWhiteSpace(SearchText);

    /// <summary>REQ-QUEUE-02a: Edit is offered only while the event is Created.</summary>
    public static bool IsEditVisible(EventListItemDto item) => item.Status == EventStatus.Created;

    /// <summary>REQ-QUEUE-04d: Delete is offered only for a Created event with no queue entries.</summary>
    public static bool IsDeleteVisible(EventListItemDto item) => item.Status == EventStatus.Created && item.EntryCount == 0;

    /// <summary>Opens the event form in edit mode (REQ-QUEUE-02a).</summary>
    public Task EditEventAsync(EventListItemDto item) =>
        _navigation.GoToAsync($"{Routes.EventForm}?eventId={item.Id}");

    protected override bool CanEditItem(EventListItemDto item) => IsEditVisible(item);

    protected override bool CanDeleteItem(EventListItemDto item) => IsDeleteVisible(item);

    protected override Task EditFromMenuAsync(EventListItemDto item) => EditEventAsync(item);

    protected override ObservableRangeCollection<EventListItemDto> Items => Events;
    protected override ObservableRangeCollection<EventListItemDto> SelectedItems => SelectedEvents;

    protected override async Task<(IEnumerable<EventListItemDto> items, int totalCount)> FetchPageAsync(
        int page, int pageSize, string query, CancellationToken ct)
    {
        var (items, total) = await _eventService.GetPagedForListAsync(page, pageSize, query, ct);
        return (items, total);
    }

    protected override Task<(IEnumerable<EventListItemDto> items, int totalCount)> FetchMoreAsync(
        int page, int pageSize, string query, CancellationToken ct = default)
        => FetchPageAsync(page, pageSize, query, ct);

    protected override string BuildDeleteConfirmMessage(IList<EventListItemDto> items) => "Delete this event?";

    protected override async Task ExecuteDeleteAsync(IEnumerable<EventListItemDto> items)
    {
        foreach (var item in items)
        {
            var (success, message) = await _eventService.DeleteAsync(item.Id);
            RunOnUiThread(() => FeedbackMessage = success ? string.Empty : message);
            if (!success) break;
        }
        await RefreshAsync();
    }

    protected override Task NavigateToAddAsync() => _navigation.GoToAsync(Routes.EventForm);

    /// <summary>A row tap opens the live screen of the event (REQ-QUEUE-03).</summary>
    protected override Task NavigateToEditAsync(EventListItemDto item) =>
        _navigation.GoToAsync($"{Routes.QueueLive}?eventId={item.Id}");

    protected override void RaiseEntityEmptyStateProperties()
    {
        OnPropertyChanged(nameof(IsEmptyNoEvents));
        OnPropertyChanged(nameof(IsEmptyNoResults));
    }
}
