using System.Globalization;
using MyVocaList.Domain.ReadModels;

namespace MyVocaList.UI.ViewModels;

/// <summary>
/// Up Next list behavior: Ready checkbox on Next 1, swipe actions and drag reorder
/// (REQ-QUEUE-13, 29, 31, 32, 42, 42a). Business rules stay in <see cref="IQueueService"/>.
/// </summary>
public partial class QueueLiveViewModel
{
    /// <summary>Id of the first Waiting entry, the only row that shows the Ready checkbox (REQ-QUEUE-29).</summary>
    public int? ReadyCheckboxEntryId => UpNext.Count > 0 ? UpNext[0].EntryId : null;

    public IAsyncRelayCommand<QueueEntryView> ToggleReadyCommand => field ??= new AsyncRelayCommand<QueueEntryView>(ToggleReadyAsync);
    public IAsyncRelayCommand<QueueEntryView> AbsentRowCommand => field ??= new AsyncRelayCommand<QueueEntryView>(AbsentRowAsync);
    public IAsyncRelayCommand<QueueEntryView> RemoveRowCommand => field ??= new AsyncRelayCommand<QueueEntryView>(RemoveRowAsync);
    public IAsyncRelayCommand<QueueEntryView> MoveToEndRowCommand => field ??= new AsyncRelayCommand<QueueEntryView>(MoveToEndRowAsync);

    /// <summary>True when the row is Waiting and may be picked up by a drag (REQ-QUEUE-32); Singing, Done and Absent never are, and nothing is while Finished (REQ-QUEUE-10).</summary>
    public bool CanDrag(int index) => !IsFinished && index >= 0 && index < Waiting.Count;

    /// <summary>True when the row is in the first Waiting rows that get the Next-3 look.</summary>
    public bool IsNextRow(QueueEntryView entry) => UpNext.Any(e => e.EntryId == entry.EntryId);

    /// <summary>True for the first row after the Next-3 rows, which carries the "Later" divider.</summary>
    public bool IsFirstLaterRow(QueueEntryView entry) => Later.Count > 0 && Later[0].EntryId == entry.EntryId;

    /// <summary>
    /// Persists a drop anywhere in the Waiting list (across Up Next and Later). Driven by the event's
    /// old/new index, never by collection order inside the callback.
    /// </summary>
    public async Task DropAsync(int oldIndex, int newIndex)
    {
        if (!CanDrag(oldIndex) || oldIndex == newIndex)
        {
            await RefreshAsync();
            return;
        }

        var (success, message) = await _queueService.MoveAsync(Waiting[oldIndex].EntryId, newIndex);
        if (!success) ShowFeedback(message);
        await RefreshAsync();
    }

    private async Task ToggleReadyAsync(QueueEntryView? entry)
    {
        if (entry is null || IsFinished) return;
        var (success, message) = await _queueService.SetReadyAsync(entry.EntryId, !entry.IsReady);
        if (!success) ShowFeedback(message);
        await RefreshAsync();
    }

    private async Task AbsentRowAsync(QueueEntryView? entry)
    {
        if (entry is null || IsFinished) return;
        var (success, message, result) = await _queueService.MarkAbsentAsync(entry.EntryId);
        if (!success) ShowFeedback(message);
        else if (!string.IsNullOrEmpty(result?.Message)) ShowFeedback(result.Message);
        await RefreshAsync();
    }

    /// <summary>Removes a Waiting row (REQ-QUEUE-20); the service captures the undo unit (REQ-QUEUE-38).</summary>
    private async Task RemoveRowAsync(QueueEntryView? entry)
    {
        if (entry is null || IsFinished) return;
        var (success, message) = await _queueService.RemoveAsync(entry.EntryId);
        ShowFeedback(success ? $"{entry.PersonName} removed" : message);
        await RefreshAsync();
    }

    private async Task MoveToEndRowAsync(QueueEntryView? entry)
    {
        if (entry is null || IsFinished || WaitingCount <= 1) return; // REQ-QUEUE-42a: no-op for a single Waiting entry
        var (success, message) = await _queueService.MoveToEndAsync(entry.EntryId);
        if (!success) ShowFeedback(message);
        await RefreshAsync();
    }
}

/// <summary>Shows the Ready checkbox only on the row whose id equals the first Waiting id.</summary>
public sealed class EntryIsReadyRowConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
        values.Length == 2 && values[0] is int id && values[1] is int first && id == first;

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Row count to list height (rows are 56 dp, plus a 40 dp Later divider when rows follow the Next-3; the list sits inside a ScrollView).</summary>
public sealed class RowsHeightConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is int n ? Math.Max(n, 1) * 56d + (n > 3 ? 40d : 0d) : 56d;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
