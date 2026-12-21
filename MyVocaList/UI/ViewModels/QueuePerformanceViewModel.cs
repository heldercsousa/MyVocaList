using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.ReadModels;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.UI.Services;

namespace MyVocaList.UI.ViewModels;

/// <summary>
/// Performance screen of the Now Singing entry (REQ-QUEUE-17, 17a, 54). Mechanical Karaoke opens the video host
/// with the video the queue repository picks; Bandoke shows the song and a lyrics area. Business rules stay in the services.
/// </summary>
[QueryProperty(nameof(EventIdRaw), "eventId")]
[QueryProperty(nameof(EntryIdRaw), "entryId")]
public partial class QueuePerformanceViewModel : ViewModelBase
{
    public const string NoVideoText = "No video";
    public const string NoSongText = "No song selected";

    private readonly IQueueService _queueService;
    private readonly IEventService _eventService;
    private readonly ISongService _songService;
    private readonly IQueueEntryRepository _entries;
    private readonly INavigationService _navigation;
    private readonly TimeProvider _time;
    private ITimer? _tick;
    private DateTime? _performanceStart;
    private int _pausedSeconds;
    private DateTime? _frozenAt;
    private bool _isPaused;

    public QueuePerformanceViewModel(
        IQueueService queueService,
        IEventService eventService,
        ISongService songService,
        IQueueEntryRepository entries,
        INavigationService navigation,
        TimeProvider time)
    {
        _queueService = queueService;
        _eventService = eventService;
        _songService = songService;
        _entries = entries;
        _navigation = navigation;
        _time = time;
    }

    /// <summary>Raised when Change song is tapped; the page hooks the song picker sheet to it.</summary>
    public event Action<int>? ChangeSongRequested;

    // Shell passes query parameters as strings.
    public string EventIdRaw { set { if (int.TryParse(value, out var id)) EventId = id; } }
    public string EntryIdRaw { set { if (int.TryParse(value, out var id)) EntryId = id; } }

    public int EventId { get; private set; }
    public int EntryId { get; private set; }

    [ObservableProperty] private string _singerName = string.Empty;
    [ObservableProperty] private string _songText = string.Empty;
    [ObservableProperty] private bool _isBandoke;
    [ObservableProperty] private string? _videoId;
    [ObservableProperty] private string _lyricsText = string.Empty;
    [ObservableProperty] private string _timerText = "0:00";
    [ObservableProperty] private string _fallbackText = string.Empty;

    public bool IsMechanical => !IsBandoke;
    public bool HasVideo => !string.IsNullOrEmpty(VideoId);
    public bool HasFallback => !string.IsNullOrEmpty(FallbackText);
    public bool ShowLyricsArea => IsBandoke && string.IsNullOrEmpty(FallbackText);

    // Blocked while Paused (REQ-QUEUE-07a); the service still enforces it.
    public IAsyncRelayCommand FinishCommand => field ??= new AsyncRelayCommand(() => RunPromotionAsync(true), () => !_isPaused);
    public IAsyncRelayCommand AbsentCommand => field ??= new AsyncRelayCommand(() => RunPromotionAsync(false), () => !_isPaused);
    public IRelayCommand ChangeSongCommand => field ??= new RelayCommand(() => ChangeSongRequested?.Invoke(EntryId));
    public IAsyncRelayCommand OpenVideoCommand => field ??= new AsyncRelayCommand(OpenVideoAsync);
    public IAsyncRelayCommand ReturnCommand => field ??= new AsyncRelayCommand(_navigation.GoBackAsync);

    /// <summary>Loads the entry, the event mode and, per mode, the video id (REQ-QUEUE-54) or the lyrics.</summary>
    public async Task LoadAsync()
    {
        var (okEvent, _, ev) = await _eventService.GetAsync(EventId);
        IsBandoke = okEvent && ev?.Mode == QueueMode.Bandoke;

        var pausedAt = okEvent && ev?.Status == EventStatus.Paused ? ev.PausedAt : null;
        var snapshot = await _queueService.GetSnapshotAsync(EventId, _time.GetUtcNow().UtcDateTime);
        QueueEntryView? entry = snapshot.NowSinging is { } s && s.EntryId == EntryId ? s : null;

        _performanceStart = entry?.PerformanceStartTime;
        _pausedSeconds = entry?.PausedSeconds ?? 0;
        _frozenAt = pausedAt;
        _isPaused = snapshot.Status == EventStatus.Paused;
        FinishCommand.NotifyCanExecuteChanged();
        AbsentCommand.NotifyCanExecuteChanged();
        UpdateTimerText();
        if (entry is not null && snapshot.Status == EventStatus.Started) StartTick(); else StopTick();

        SingerName = entry?.PersonName ?? string.Empty;
        SongText = entry?.SongTitle is null ? string.Empty
            : string.IsNullOrEmpty(entry.ArtistName) ? entry.SongTitle : $"{entry.SongTitle} - {entry.ArtistName}";

        VideoId = null;
        LyricsText = string.Empty;
        if (entry?.SongId is not { } songId)
        {
            FallbackText = IsBandoke ? NoSongText : NoVideoText;
        }
        else if (IsBandoke)
        {
            var song = await _songService.GetSongByIdAsync(songId);
            LyricsText = song?.Lyrics ?? string.Empty;
            FallbackText = string.Empty;
        }
        else
        {
            VideoId = await _entries.PickVideoIdAsync(songId);
            FallbackText = HasVideo ? string.Empty : NoVideoText;
        }

        OnPropertyChanged(nameof(IsMechanical));
        OnPropertyChanged(nameof(HasVideo));
        OnPropertyChanged(nameof(HasFallback));
        OnPropertyChanged(nameof(ShowLyricsArea));
    }

    /// <summary>Call when the page disappears: the one-second tick stops.</summary>
    public void OnLeave() => StopTick();

    // Elapsed = (now, or PausedAt while Paused) - start - paused seconds (REQ-QUEUE-07, 08).
    private void UpdateTimerText()
    {
        if (_performanceStart is not { } start) { TimerText = "0:00"; return; }
        var end = _frozenAt ?? _time.GetUtcNow().UtcDateTime;
        var t = end - start - TimeSpan.FromSeconds(_pausedSeconds);
        if (t < TimeSpan.Zero) t = TimeSpan.Zero;
        TimerText = t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{(int)t.TotalMinutes}:{t.Seconds:00}";
    }

    private void StartTick() =>
        _tick ??= _time.CreateTimer(_ => UpdateTimerText(), null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));

    private void StopTick()
    {
        _tick?.Dispose();
        _tick = null;
    }

    private Task OpenVideoAsync() =>
        HasVideo ? _navigation.GoToAsync($"{Routes.YouTubePlayer}?v={VideoId}") : Task.CompletedTask;

    private async Task RunPromotionAsync(bool afterFinish)
    {
        var (success, message, result) = afterFinish
            ? await _queueService.FinishSingerAsync(EntryId)
            : await _queueService.MarkAbsentAsync(EntryId);
        if (!success) FallbackText = message;
        else if (result is { Outcome: PromotionOutcome.NeedsReadyDecision, CandidateEntryId: { } candidate })
        {
            // REQ-QUEUE-17c: the live screen hosts the Ready-check sheet; hand it the candidate and the Finish flag.
            await _navigation.GoToAsync($"..?readyCandidate={candidate}&readyAfterFinish={afterFinish}");
        }
        else await _navigation.GoBackAsync();
    }
}
