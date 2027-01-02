using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.ReadModels;

namespace MyVocaList.UI.ViewModels;

/// <summary>Primary state-driven bottom-bar button (REQ-QUEUE-06, 06a, 30, 41). Business rules stay in the services.</summary>
public partial class QueueLiveViewModel
{
    private bool HasSung => DoneCount + AbsentCount > 0;

    /// <summary>Label of the primary button for the current state.</summary>
    public string PrimaryText => Status switch
    {
        EventStatus.Created => "Start event",
        EventStatus.Started or EventStatus.Paused when !IsEmpty => "Finish",
        _ when HasSung => "Next singer",
        _ => "Start singer"
    };

    /// <summary>False while Paused or Finished, and while Started with nobody singing and nobody Waiting.</summary>
    public bool IsPrimaryEnabled => Status switch
    {
        EventStatus.Created => true,
        EventStatus.Started => !IsEmpty || WaitingCount > 0,
        _ => false
    };

    public IAsyncRelayCommand PrimaryCommand => field ??= new AsyncRelayCommand(PrimaryAsync);

    partial void OnStatusChanged(EventStatus value) => RaisePrimaryChanged();
    partial void OnIsEmptyChanged(bool value) => RaisePrimaryChanged();
    partial void OnWaitingCountChanged(int value) => RaisePrimaryChanged();
    partial void OnDoneCountChanged(int value) => RaisePrimaryChanged();
    partial void OnAbsentCountChanged(int value) => RaisePrimaryChanged();

    private void RaisePrimaryChanged()
    {
        OnPropertyChanged(nameof(PrimaryText));
        OnPropertyChanged(nameof(IsPrimaryEnabled));
    }

    private async Task PrimaryAsync()
    {
        if (!IsPrimaryEnabled) return;

        if (Status == EventStatus.Created)
        {
            var (success, message, _) = await _eventService.StartAsync(EventId);
            if (!success) ShowFeedback(message);
        }
        else if (!IsEmpty)
        {
            await FinishCommand.ExecuteAsync(null);
            return;
        }
        else
        {
            var (success, message, result) = await _queueService.PromoteNextAsync(EventId);
            if (!success) ShowFeedback(message);
            else if (result is { Outcome: PromotionOutcome.NeedsReadyDecision } needs)
            {
                _readyCheckOrigin = ReadyCheckOrigin.MainButton;
                await RefreshAsync();
                ShowReadyCheck(needs.CandidateEntryId);
                return;
            }
            else if (!string.IsNullOrEmpty(result?.Message)) ShowFeedback(result.Message);
        }

        await RefreshAsync();
    }
}
