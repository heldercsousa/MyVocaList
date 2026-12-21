using MyVocaList.Domain.ReadModels;

namespace MyVocaList.UI.ViewModels;

/// <summary>
/// Ready-check sheet state and handlers (REQ-QUEUE-30, 30a, 30b, 38a). The UI only renders the service outcome;
/// loop avoidance lives in the service.
/// </summary>
public partial class QueueLiveViewModel
{
    private const string NothingToMoveMessage = "Tick Ready or add another singer";

    /// <summary>True while the Ready-check sheet is shown; the page hosts it (T-047b).</summary>
    [ObservableProperty] private bool _isReadyCheckSheetOpen;

    /// <summary>Moves the not-Ready candidate to the end of the next three. Bound to "Move to end of Next 3".</summary>
    public IAsyncRelayCommand MoveToEndCommand => field ??= new AsyncRelayCommand(MoveToEndAsync);

    /// <summary>Cancel, Back and tap outside; changes nothing. The parameter is ignored.</summary>
    public IRelayCommand<string?> DismissReadyCheckCommand => field ??= new RelayCommand<string?>(_ => IsReadyCheckSheetOpen = false);

    private int? _pendingReadyCandidate;
    private bool _pendingReadyAfterFinish;

    // Back-navigation query from the performance view (REQ-QUEUE-17c); applied once the screen has loaded.
    public string ReadyCandidateRaw { set { if (int.TryParse(value, out var id)) _pendingReadyCandidate = id; } }
    public string ReadyAfterFinishRaw { set { if (bool.TryParse(value, out var b)) _pendingReadyAfterFinish = b; } }

    private void ApplyPendingReadyCheck()
    {
        if (_pendingReadyCandidate is not { } candidate) return;
        _pendingReadyCandidate = null;
        ReadyCheckCandidateEntryId = candidate;
        ReadyCheckAfterFinish = _pendingReadyAfterFinish;
        IsReadyCheckSheetOpen = true;
    }

    partial void OnReadyDecisionNeeded(PromotionResult result, bool afterFinish) => IsReadyCheckSheetOpen = true;

    private async Task MoveToEndAsync()
    {
        if (ReadyCheckCandidateEntryId is not { } entryId) return;

        var (success, message, result) = await _queueService.MoveToEndOfNext3Async(entryId, ReadyCheckAfterFinish);

        if (success && result is { Outcome: PromotionOutcome.NeedsReadyDecision } needs)
        {
            ReadyCheckCandidateEntryId = needs.CandidateEntryId;
            IsReadyCheckSheetOpen = true;
        }
        else
        {
            IsReadyCheckSheetOpen = false;
            if (!success) ShowFeedback(message);
            else if (result is { Outcome: PromotionOutcome.NothingToMove }) ShowFeedback(NothingToMoveMessage);
            else if (!string.IsNullOrEmpty(result?.Message)) ShowFeedback(result.Message);
        }

        await RefreshAsync();
    }
}
