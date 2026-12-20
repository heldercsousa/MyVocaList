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
    [ObservableProperty] private string _fallbackText = string.Empty;

    public bool IsMechanical => !IsBandoke;
    public bool HasVideo => !string.IsNullOrEmpty(VideoId);
    public bool HasFallback => !string.IsNullOrEmpty(FallbackText);
    public bool ShowLyricsArea => IsBandoke && string.IsNullOrEmpty(FallbackText);

    public IAsyncRelayCommand FinishCommand => field ??= new AsyncRelayCommand(() => RunPromotionAsync(true));
    public IAsyncRelayCommand AbsentCommand => field ??= new AsyncRelayCommand(() => RunPromotionAsync(false));
    public IRelayCommand ChangeSongCommand => field ??= new RelayCommand(() => ChangeSongRequested?.Invoke(EntryId));
    public IAsyncRelayCommand OpenVideoCommand => field ??= new AsyncRelayCommand(OpenVideoAsync);
    public IAsyncRelayCommand ReturnCommand => field ??= new AsyncRelayCommand(_navigation.GoBackAsync);

    /// <summary>Loads the entry, the event mode and, per mode, the video id (REQ-QUEUE-54) or the lyrics.</summary>
    public async Task LoadAsync()
    {
        var (okEvent, _, ev) = await _eventService.GetAsync(EventId);
        IsBandoke = okEvent && ev?.Mode == QueueMode.Bandoke;

        var snapshot = await _queueService.GetSnapshotAsync(EventId, _time.GetUtcNow().UtcDateTime);
        QueueEntryView? entry = snapshot.NowSinging is { } s && s.EntryId == EntryId ? s : null;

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

    private Task OpenVideoAsync() =>
        HasVideo ? _navigation.GoToAsync($"{Routes.YouTubePlayer}?v={VideoId}") : Task.CompletedTask;

    private async Task RunPromotionAsync(bool afterFinish)
    {
        var (success, message, _) = afterFinish
            ? await _queueService.FinishSingerAsync(EntryId)
            : await _queueService.MarkAbsentAsync(EntryId);
        if (!success) FallbackText = message;
        else await _navigation.GoBackAsync();
    }
}
