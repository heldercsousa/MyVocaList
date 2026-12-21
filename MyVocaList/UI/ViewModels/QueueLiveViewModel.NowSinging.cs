using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.ReadModels;
using MyVocaList.Navigation;

namespace MyVocaList.UI.ViewModels;

/// <summary>Now Singing card state and actions (REQ-QUEUE-12, 21, 30, 34). Business rules stay in the services.</summary>
public partial class QueueLiveViewModel
{
    private QueueEntryView? _singing;
    private ITimer? _displayTick;
    private DateTime? _frozenAt;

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

    // Finish and Absent of the Now Singing entry are blocked while Paused (REQ-QUEUE-07a); the service still enforces it.
    public IAsyncRelayCommand FinishCommand => field ??= new AsyncRelayCommand(FinishAsync, () => Status != EventStatus.Paused);
    public IAsyncRelayCommand AbsentCommand => field ??= new AsyncRelayCommand(AbsentAsync, () => Status != EventStatus.Paused);
    public IRelayCommand ChangeSongCommand => field ??= new RelayCommand(ChangeSong);
    public IAsyncRelayCommand OpenCommand => field ??= new AsyncRelayCommand(OpenAsync);

    private async Task ApplyNowSingingAsync(QueueSnapshot s)
    {
        _frozenAt = null;
        if (s.Status == EventStatus.Paused && s.NowSinging is not null)
        {
            var (ok, _, ev) = await _eventService.GetAsync(EventId);
            if (ok && ev?.Status == EventStatus.Paused) _frozenAt = ev.PausedAt;
        }
        ApplyNowSinging(s);
    }

    private void ApplyNowSinging(QueueSnapshot s)
    {
        FinishCommand.NotifyCanExecuteChanged();
        AbsentCommand.NotifyCanExecuteChanged();
        _singing = s.NowSinging;
        IsEmpty = _singing is null;
        SingerName = _singing?.PersonName ?? string.Empty;
        SongText = _singing is null ? string.Empty
            : _singing.SongTitle is null ? "No song"
            : string.IsNullOrEmpty(_singing.ArtistName) ? _singing.SongTitle : $"{_singing.SongTitle} - {_singing.ArtistName}";
        UpdateTimerText();
        if (s.Status == EventStatus.Started) StartDisplayTick(); else StopDisplayTick();
    }

    // Elapsed = (now, or PausedAt while Paused) - start - paused seconds (REQ-QUEUE-07, 08, 12).
    private void UpdateTimerText()
    {
        if (_singing?.PerformanceStartTime is not { } start) { TimerText = "0:00"; return; }
        var t = (_frozenAt ?? _time.GetUtcNow().UtcDateTime) - start - TimeSpan.FromSeconds(_singing.PausedSeconds);
        TimerText = FormatElapsed(t < TimeSpan.Zero ? TimeSpan.Zero : t);
    }

    private void StartDisplayTick() =>
        _displayTick ??= _time.CreateTimer(_ => { UpdateTimerText(); UpdateElapsedText(); }, null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));

    private void StopDisplayTick()
    {
        _displayTick?.Dispose();
        _displayTick = null;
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

    // Card tap opens the performance screen of the singing entry (REQ-QUEUE-17).
    private Task OpenAsync() => _singing is { } entry
        ? _navigation.GoToAsync($"{Routes.QueuePerformance}?eventId={EventId}&entryId={entry.EntryId}")
        : Task.CompletedTask;

    private void ChangeSong()
    {
        if (_singing is not { } entry) return;
        SongPickerTargetEntryId = entry.EntryId;
        OnChangeSongRequested(entry.EntryId);
    }
}
