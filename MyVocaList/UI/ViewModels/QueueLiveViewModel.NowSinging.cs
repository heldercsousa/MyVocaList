using MyVocaList.Domain.ReadModels;

namespace MyVocaList.UI.ViewModels;

/// <summary>Now Singing card state and actions (REQ-QUEUE-12, 21, 30, 34). Business rules stay in the services.</summary>
public partial class QueueLiveViewModel
{
    private QueueEntryView? _singing;

    /// <summary>Raised when the next waiting singer is not Ready and the admin must decide; T-050 implements it.</summary>
    partial void OnReadyDecisionNeeded(PromotionResult result, bool afterFinish);

    /// <summary>Raised when Change song is tapped; T-047b implements it.</summary>
    partial void OnChangeSongRequested(int entryId);

    [ObservableProperty] private string _singerName = string.Empty;
    [ObservableProperty] private string _songText = string.Empty;
    [ObservableProperty] private string _timerText = "0:00";
    [ObservableProperty] private bool _isEmpty = true;

    public int? ReadyCheckCandidateEntryId { get; private set; }
    public bool ReadyCheckAfterFinish { get; private set; }
    public int? SongPickerTargetEntryId { get; private set; }

    public IAsyncRelayCommand FinishCommand => field ??= new AsyncRelayCommand(FinishAsync);
    public IAsyncRelayCommand AbsentCommand => field ??= new AsyncRelayCommand(AbsentAsync);
    public IRelayCommand ChangeSongCommand => field ??= new RelayCommand(ChangeSong);
    public IRelayCommand OpenCommand => field ??= new RelayCommand(() => { });

    private void ApplyNowSinging(QueueSnapshot s)
    {
        _singing = s.NowSinging;
        IsEmpty = _singing is null;
        SingerName = _singing?.PersonName ?? string.Empty;
        SongText = _singing is null ? string.Empty
            : _singing.SongTitle is null ? "No song"
            : string.IsNullOrEmpty(_singing.ArtistName) ? _singing.SongTitle : $"{_singing.SongTitle} - {_singing.ArtistName}";
        TimerText = _singing?.PerformanceStartTime is { } start
            ? FormatElapsed(_time.GetUtcNow().UtcDateTime - start)
            : "0:00";
    }

    private async Task LoadEventNameAsync()
    {
        var (success, _, entity) = await _eventService.GetAsync(EventId);
        if (success && entity is not null) EventName = entity.Name;
    }

    private Task FinishAsync() => RunPromotionAsync(afterFinish: true);
    private Task AbsentAsync() => RunPromotionAsync(afterFinish: false);

    private async Task RunPromotionAsync(bool afterFinish)
    {
        if (_singing is not { } entry) return;
        var (success, message, result) = afterFinish
            ? await _queueService.FinishSingerAsync(entry.EntryId)
            : await _queueService.MarkAbsentAsync(entry.EntryId);

        if (!success) ShowFeedback(message);
        else if (result is { Outcome: PromotionOutcome.NeedsReadyDecision } needs)
        {
            ReadyCheckCandidateEntryId = needs.CandidateEntryId;
            ReadyCheckAfterFinish = afterFinish;
            OnReadyDecisionNeeded(needs, afterFinish);
        }
        else if (!string.IsNullOrEmpty(result?.Message)) ShowFeedback(result.Message);

        await RefreshAsync();
    }

    private void ChangeSong()
    {
        if (_singing is not { } entry) return;
        SongPickerTargetEntryId = entry.EntryId;
        OnChangeSongRequested(entry.EntryId);
    }
}
