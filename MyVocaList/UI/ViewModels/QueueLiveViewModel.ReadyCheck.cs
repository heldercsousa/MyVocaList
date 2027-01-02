using MyVocaList.Domain.ReadModels;

namespace MyVocaList.UI.ViewModels;

/// <summary>
/// Ready-check sheet state and handlers (REQ-QUEUE-30, 30a, 30b, 30c, 38a, 38b). The UI only renders the service outcome;
/// loop avoidance lives in the service.
/// </summary>
public partial class QueueLiveViewModel
{
    /// <summary>The action that opened the Ready-check sheet; it decides what joins the undo unit.</summary>
    private enum ReadyCheckOrigin { MainButton, Finish, Absent }

    private const string UnknownSingerName = "next singer";
    private const string NothingToMoveMessage = "Tick Ready or add another singer";

    /// <summary>True while the Ready-check sheet is shown; the page hosts it (T-047b).</summary>
    [ObservableProperty] private bool _isReadyCheckSheetOpen;

    [ObservableProperty] private string _readyCheckStartText = string.Empty;
    [ObservableProperty] private string _readyCheckMoveText = string.Empty;
    [ObservableProperty] private bool _isReadyCheckMoveVisible;

    private ReadyCheckOrigin _readyCheckOrigin;

    public bool ReadyCheckAfterFinish => _readyCheckOrigin == ReadyCheckOrigin.Finish;

    /// <summary>Starts the not-Ready candidate anyway. Bound to "Start &lt;name&gt; now".</summary>
    public IAsyncRelayCommand StartNowCommand => field ??= new AsyncRelayCommand(StartNowAsync);

    /// <summary>Moves the not-Ready candidate to the end of the next three. Bound to the move button.</summary>
    public IAsyncRelayCommand MoveToEndCommand => field ??= new AsyncRelayCommand(MoveToEndAsync);

    /// <summary>Cancel, Back and tap outside; changes nothing. The parameter is ignored.</summary>
    public IRelayCommand<string?> DismissReadyCheckCommand => field ??= new RelayCommand<string?>(_ => IsReadyCheckSheetOpen = false);

    private int? _pendingReadyCandidate;
    private bool _pendingReadyAfterFinish;

    // Back-navigation query from the performance view (REQ-QUEUE-17c); applied once the screen has loaded.
    public string ReadyCandidateRaw { set { if (int.TryParse(value, out var id)) _pendingReadyCandidate = id; } }
    public string ReadyAfterFinishRaw { set { if (bool.TryParse(value, out var b)) _pendingReadyAfterFinish = b; } }

    // The performance view only offers Finish and Absent, so "not after Finish" means Absent there.
    private void ApplyPendingReadyCheck()
    {
        if (_pendingReadyCandidate is not { } candidate) return;
        _pendingReadyCandidate = null;
        _readyCheckOrigin = _pendingReadyAfterFinish ? ReadyCheckOrigin.Finish : ReadyCheckOrigin.Absent;
        ShowReadyCheck(candidate);
    }

    // Call after a refresh: the candidate can be the singer who just finished, appended again by that action.
    private void ShowReadyCheck(int? candidateId)
    {
        ReadyCheckCandidateEntryId = candidateId;
        var name = Waiting.FirstOrDefault(e => e.EntryId == candidateId)?.PersonName;
        ReadyCheckStartText = $"Start {(string.IsNullOrWhiteSpace(name) ? UnknownSingerName : name)} now";
        ReadyCheckMoveText = WaitingCount == 2 ? "Move to end" : "Move to 3rd";
        IsReadyCheckMoveVisible = WaitingCount > 1;
        IsReadyCheckSheetOpen = true;
    }

    private async Task StartNowAsync()
    {
        if (ReadyCheckCandidateEntryId is not { } entryId) return;

        var extendsPrevious = _readyCheckOrigin != ReadyCheckOrigin.MainButton;
        var (success, message, result) = await _queueService.StartNotReadyAsync(entryId, extendsPrevious);

        IsReadyCheckSheetOpen = false;
        if (!success) ShowFeedback(message);
        else if (!string.IsNullOrEmpty(result?.Message)) ShowFeedback(result.Message);

        await RefreshAsync();
    }

    private async Task MoveToEndAsync()
    {
        if (ReadyCheckCandidateEntryId is not { } entryId) return;

        var (success, message, result) = await _queueService.MoveToEndOfNext3Async(entryId, ReadyCheckAfterFinish);

        if (success && result is { Outcome: PromotionOutcome.NeedsReadyDecision } needs)
        {
            await RefreshAsync();
            ShowReadyCheck(needs.CandidateEntryId);
            return;
        }

        IsReadyCheckSheetOpen = false;
        if (!success) ShowFeedback(message);
        else if (result is { Outcome: PromotionOutcome.NothingToMove }) ShowFeedback(NothingToMoveMessage);
        else if (!string.IsNullOrEmpty(result?.Message)) ShowFeedback(result.Message);

        await RefreshAsync();
    }
}
