using MyVocaList.Domain.ReadModels;

namespace MyVocaList.UI.ViewModels;

/// <summary>Hook-ups of the Add-singer and Song-picker sheets on the live page (REQ-QUEUE-15, 25, 34).</summary>
public partial class QueueLiveViewModel
{
    /// <summary>The Add-singer sheet state; the page binds the sheet to it.</summary>
    public AddSingerSheetViewModel AddSingerSheet { get; }

    /// <summary>The Song-picker sheet state; the page binds the sheet to it.</summary>
    public SongPickerSheetViewModel SongPicker { get; }

    /// <summary>The task of the latest refresh caused by a sheet; lets tests await it.</summary>
    public Task PendingSheetRefresh { get; private set; } = Task.CompletedTask;

    /// <summary>Tap on a Waiting row's song area; opens the picker for that entry (REQ-QUEUE-34).</summary>
    public IRelayCommand<QueueEntryView?> ChangeRowSongCommand => field ??=
        new RelayCommand<QueueEntryView?>(row =>
    {
        if (row is not null) SongPicker.OpenFor(row.EntryId);
    });

    /// <summary>Back press on the live page: closes the open sheet, if any, and reports the press as handled (REQ-QUEUE-17d).</summary>
    public bool HandleBack()
    {
        if (AddSingerSheet.IsOpen) AddSingerSheet.CloseCommand.Execute(null);
        else if (SongPicker.IsOpen) SongPicker.CloseCommand.Execute(null);
        else if (IsReadyCheckSheetOpen) DismissReadyCheckCommand.Execute(null);
        else if (IsEndEventSheetOpen) CancelEndEventCommand.Execute(null);
        else return false;

        return true;
    }

    partial void OnAddSingerRequested() => AddSingerSheet.Open(EventId);

    partial void OnChangeSongRequested(int entryId) => SongPicker.OpenFor(entryId);
}
