using MyVocaList.Contracts.DTOs.List;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.UI.Collections;

namespace MyVocaList.UI.ViewModels;

/// <summary>
/// Song picker sheet (REQ-QUEUE-34, 35): searches the catalog and links the chosen song, or clears the link, for one queue entry.
/// The live page opens it with <see cref="OpenFor"/> from its change-song hook and refreshes when <see cref="SongSaved"/> fires.
/// </summary>
public partial class SongPickerSheetViewModel : ViewModelBase
{
    public const int MaxResults = 20;

    private readonly IQueueService _queueService;
    private readonly ISongRepository _songRepository;

    public SongPickerSheetViewModel(IQueueService queueService, ISongRepository songRepository)
    {
        _queueService = queueService;
        _songRepository = songRepository;
    }

    /// <summary>Raised after the song link was saved or cleared; the host reloads the queue.</summary>
    public event Action? SongSaved;

    [ObservableProperty] private bool _isOpen;
    [ObservableProperty] private string _query = string.Empty;
    [ObservableProperty] private string _feedback = string.Empty;

    /// <summary>The queue entry the sheet changes the song of.</summary>
    public int? TargetEntryId { get; private set; }

    public ObservableRangeCollection<SongListItemDto> Results { get; } = [];

    public IAsyncRelayCommand SearchCommand => field ??= new AsyncRelayCommand(() => SearchAsync());
    public IAsyncRelayCommand<SongListItemDto?> PickCommand => field ??= new AsyncRelayCommand<SongListItemDto?>(PickAsync);
    public IAsyncRelayCommand NoSongCommand => field ??= new AsyncRelayCommand(() => SaveAsync(null));
    public IRelayCommand CloseCommand => field ??= new RelayCommand(Close);

    /// <summary>Opens the sheet for an entry (Now Singing or a Waiting row).</summary>
    public void OpenFor(int entryId)
    {
        TargetEntryId = entryId;
        Query = string.Empty;
        Feedback = string.Empty;
        Results.Clear();
        IsOpen = true;
    }

    public void Close() => IsOpen = false;

    /// <summary>Runs the picker search for <see cref="Query"/>; a blank query shows no rows.</summary>
    public async Task SearchAsync(CancellationToken ct = default)
    {
        var rows = await _songRepository.SearchForPickerAsync(Query, MaxResults, ct);
        RunOnUiThread(() => Results.ReplaceRange(rows));
    }

    private Task PickAsync(SongListItemDto? song) => song is null ? Task.CompletedTask : SaveAsync(song.Id);

    private async Task SaveAsync(int? songId)
    {
        if (TargetEntryId is not { } entryId) return;

        var (success, message) = await _queueService.SetSongAsync(entryId, songId);
        if (success)
        {
            IsOpen = false;
            SongSaved?.Invoke();
        }
        else
        {
            Feedback = message;
        }
    }
}
