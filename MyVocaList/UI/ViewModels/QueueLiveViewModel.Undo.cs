using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.ReadModels;

namespace MyVocaList.UI.ViewModels;

/// <summary>Undo control and Finished/Paused page states (REQ-QUEUE-10, 15, 37, 39, 39a, 40). Rules stay in the services.</summary>
public partial class QueueLiveViewModel
{
    [ObservableProperty] private bool _canUndo;

    /// <summary>Undo is hidden once the event is Finished (REQ-QUEUE-40).</summary>
    public bool IsUndoVisible => Status != EventStatus.Finished;

    /// <summary>Add singer is available in every status except Finished (REQ-QUEUE-15).</summary>
    public bool IsAddSingerVisible => Status != EventStatus.Finished;

    public IAsyncRelayCommand UndoCommand => field ??= new AsyncRelayCommand(UndoAsync, () => CanUndo);

    partial void OnCanUndoChanged(bool value) => UndoCommand.NotifyCanExecuteChanged();

    private void ApplyUndo(QueueSnapshot s)
    {
        CanUndo = s.CanUndo && s.Status != EventStatus.Finished;
        OnPropertyChanged(nameof(IsUndoVisible));
        OnPropertyChanged(nameof(IsAddSingerVisible));
    }

    private async Task UndoAsync()
    {
        var (success, message) = await _undoService.UndoAsync(EventId);
        if (!success) ShowFeedback(message);
        await RefreshAsync();
    }
}
