using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.ReadModels;
using MyVocaList.UI.Collections;
using MyVocaList.UI.Services;

namespace MyVocaList.UI.ViewModels;

/// <summary>
/// Core of the live queue screen: header, event menu, refresh, screen-awake, 60 s estimate refresh,
/// feedback line and section state (REQ-QUEUE-11, 13, 14, 16, 17b, 43, 45, 47). Business rules stay in the services.
/// </summary>
[QueryProperty(nameof(EventIdRaw), "eventId")]
[QueryProperty(nameof(ReadyCandidateRaw), "readyCandidate")]
[QueryProperty(nameof(ReadyAfterFinishRaw), "readyAfterFinish")]
public partial class QueueLiveViewModel : ViewModelBase
{
    private const int HighlightedCount = 3;
    private static readonly TimeSpan EstimateRefreshPeriod = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan FeedbackDuration = TimeSpan.FromSeconds(4);

    private readonly IQueueService _queueService;
    private readonly IEventService _eventService;
    private readonly IScreenAwakeService _screenAwake;
    private readonly TimeProvider _time;
    private readonly ILogger<QueueLiveViewModel> _logger;
    private readonly IQueueUndoService _undoService;
    private readonly INavigationService _navigation;
    private ITimer? _estimateTimer;
    private ITimer? _feedbackTimer;
    private int _feedbackVersion;
    private TimeSpan _elapsedBase;
    private DateTime _elapsedAt;

    public QueueLiveViewModel(
        IQueueService queueService,
        IEventService eventService,
        IScreenAwakeService screenAwake,
        TimeProvider time,
        ILogger<QueueLiveViewModel> logger,
        AddSingerSheetViewModel addSingerSheet,
        SongPickerSheetViewModel songPicker,
        IQueueUndoService undoService,
        INavigationService navigation)
    {
        _navigation = navigation;
        _undoService = undoService;
        _queueService = queueService;
        _eventService = eventService;
        _screenAwake = screenAwake;
        _time = time;
        _logger = logger;
        AddSingerSheet = addSingerSheet;
        SongPicker = songPicker;
        AddSingerSheet.SingerAdded += (_, _) => PendingSheetRefresh = RefreshSafeAsync();
        AddSingerSheet.AlreadyInQueue += (_, message) => ShowFeedback(message);
        SongPicker.SongSaved += () => PendingSheetRefresh = RefreshSafeAsync();

        PauseCommand = new AsyncRelayCommand(PauseAsync);
        ResumeCommand = new AsyncRelayCommand(ResumeAsync);
        EndEventCommand = new RelayCommand(() => OnEndEventRequested());
        AddSingerCommand = new RelayCommand(() => OnAddSingerRequested());
    }

    /// <summary>Raised by the End event menu item; the sheet hook-up implements it (T-047b).</summary>
    partial void OnEndEventRequested();

    /// <summary>Raised by the Add singer button; the sheet hook-up implements it (T-047b).</summary>
    partial void OnAddSingerRequested();

    // Shell passes query parameters as strings.
    public string EventIdRaw { set { if (int.TryParse(value, out var id)) EventId = id; } }

    public int EventId { get; private set; }

    public IAsyncRelayCommand PauseCommand { get; }
    public IAsyncRelayCommand ResumeCommand { get; }
    public IRelayCommand EndEventCommand { get; }
    public IRelayCommand AddSingerCommand { get; }

    /// <summary>All Waiting rows in queue order; the single draggable list (REQ-QUEUE-32).</summary>
    public ObservableRangeCollection<QueueEntryView> Waiting { get; } = [];
    public ObservableRangeCollection<QueueEntryView> UpNext { get; } = [];
    public ObservableRangeCollection<QueueEntryView> Later { get; } = [];
    public ObservableRangeCollection<QueueEntryView> Done { get; } = [];
    public ObservableRangeCollection<QueueEntryView> Absent { get; } = [];

    /// <summary>The task of the latest timer-driven refresh; lets tests await it.</summary>
    public Task PendingTick { get; private set; } = Task.CompletedTask;

    [ObservableProperty] private string _eventName = string.Empty;
    [ObservableProperty] private EventStatus _status = EventStatus.Created;
    [ObservableProperty] private string _statusText = "Created";
    [ObservableProperty] private string _elapsedText = "0:00";
    [ObservableProperty] private string _estimatedCompletionText = "--";
    [ObservableProperty] private int _round = 1;
    [ObservableProperty] private int _waitingCount;
    [ObservableProperty] private int _doneCount;
    [ObservableProperty] private int _absentCount;
    [ObservableProperty] private string _feedbackText = string.Empty;
    [ObservableProperty] private bool _isDoneExpanded;
    [ObservableProperty] private bool _isAbsentExpanded;

    public bool IsPauseVisible => Status == EventStatus.Started;
    public bool IsResumeVisible => Status == EventStatus.Paused;
    public bool IsEndEventVisible => Status is EventStatus.Started or EventStatus.Paused;
    /// <summary>True while the event is Finished: the screen is read-only (REQ-QUEUE-10).</summary>
    public bool IsFinished => Status == EventStatus.Finished;
    /// <summary>Inverse of <see cref="IsFinished"/>; binds the row gestures (swipe, Ready tap) in XAML.</summary>
    public bool IsRowInteractive => !IsFinished;
    public bool HasFeedback => !string.IsNullOrEmpty(FeedbackText);
    public string DoneTitle => $"Done ({DoneCount})";
    public string AbsentTitle => $"Absent ({AbsentCount})";

    partial void OnFeedbackTextChanged(string value) => OnPropertyChanged(nameof(HasFeedback));

    /// <summary>Loads the event's snapshot and starts the estimate timer when Started.</summary>
    public async Task LoadAsync(int eventId)
    {
        EventId = eventId;
        await LoadEventNameAsync();
        await RefreshAsync();
        ApplyPendingReadyCheck();
    }

    /// <summary>Re-reads the snapshot (REQ-QUEUE-16) and applies header, sections, screen-awake and timer.</summary>
    public async Task RefreshAsync()
    {
        var snapshot = await _queueService.GetSnapshotAsync(EventId, _time.GetUtcNow().UtcDateTime);
        Apply(snapshot);
        await ApplyNowSingingAsync(snapshot);
        ApplyUndo(snapshot);
    }

    /// <summary>Shows a transient message in the feedback line; it clears itself after <see cref="FeedbackDuration"/> (REQ-QUEUE-47).</summary>
    public void ShowFeedback(string message)
    {
        FeedbackText = message;
        _feedbackTimer?.Dispose();
        var version = ++_feedbackVersion;
        _feedbackTimer = _time.CreateTimer(_ =>
        {
            // A stale callback from a replaced message must not wipe the newer one.
            if (version == _feedbackVersion) FeedbackText = string.Empty;
        }, null, FeedbackDuration, Timeout.InfiniteTimeSpan);
    }

    /// <summary>Call when the page disappears: screen may sleep again and the timer stops.</summary>
    public void OnLeave()
    {
        _screenAwake.SetKeepScreenOn(false);
        StopTimer();
        StopDisplayTick();
    }

    private void Apply(QueueSnapshot s)
    {
        Status = s.Status;
        StatusText = s.Status switch
        {
            EventStatus.Started => "LIVE",
            EventStatus.Paused => "Paused",
            EventStatus.Finished => "Finished",
            _ => "Created"
        };
        _elapsedBase = s.Elapsed;
        _elapsedAt = _time.GetUtcNow().UtcDateTime;
        ElapsedText = FormatElapsed(s.Elapsed);
        EstimatedCompletionText = s.EstimatedCompletion is { } e
            ? DateTime.SpecifyKind(e, DateTimeKind.Utc).ToLocalTime().ToString("t")
            : "--";
        Round = s.Round;
        WaitingCount = s.WaitingCount;
        DoneCount = s.DoneCount;
        AbsentCount = s.AbsentCount;

        Waiting.ReplaceRange(s.Waiting);
        UpNext.ReplaceRange(s.Waiting.Take(HighlightedCount));
        Later.ReplaceRange(s.Waiting.Skip(HighlightedCount));
        Done.ReplaceRange(s.Done);
        Absent.ReplaceRange(s.Absent);

        OnPropertyChanged(nameof(IsPauseVisible));
        OnPropertyChanged(nameof(IsResumeVisible));
        OnPropertyChanged(nameof(IsEndEventVisible));
        OnPropertyChanged(nameof(IsFinished));
        OnPropertyChanged(nameof(IsRowInteractive));
        OnPropertyChanged(nameof(DoneTitle));
        OnPropertyChanged(nameof(AbsentTitle));

        var started = s.Status == EventStatus.Started;
        _screenAwake.SetKeepScreenOn(started);
        if (started) StartTimer(); else StopTimer();
    }

    // While Started the header clock advances from the last snapshot; while Paused it stays frozen (REQ-QUEUE-11).
    private void UpdateElapsedText() =>
        ElapsedText = FormatElapsed(_elapsedBase + (_time.GetUtcNow().UtcDateTime - _elapsedAt));

    private static string FormatElapsed(TimeSpan t) =>
        t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{(int)t.TotalMinutes}:{t.Seconds:00}";

    private void StartTimer() =>
        _estimateTimer ??= _time.CreateTimer(_ => PendingTick = RefreshSafeAsync(), null, EstimateRefreshPeriod, EstimateRefreshPeriod);

    private void StopTimer()
    {
        _estimateTimer?.Dispose();
        _estimateTimer = null;
    }

    private async Task RefreshSafeAsync()
    {
        try { await RefreshAsync(); }
        catch (Exception ex) { _logger.LogWarning(ex, "Live queue estimate refresh failed"); }
    }

    private async Task PauseAsync()
    {
        var (success, message, _) = await _eventService.PauseAsync(EventId);
        if (!success) ShowFeedback(message);
        await RefreshAsync();
    }

    private async Task ResumeAsync()
    {
        var (success, message, _) = await _eventService.ResumeAsync(EventId);
        if (!success) ShowFeedback(message);
        await RefreshAsync();
    }
}
