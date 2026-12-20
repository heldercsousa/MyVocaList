using Microsoft.Extensions.DependencyInjection;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.ReadModels;
using MyVocaList.Domain.RepositoryInterface;

namespace MyVocaList.Services;

public partial class QueueService
{
    internal const string NotMovableMessage = "Only a waiting entry can be moved";

    /// <inheritdoc />
    public Task<(bool success, string message)> MoveAsync(int entryId, int newIndex, CancellationToken ct = default)
        => uow.ExecuteAsync<(bool success, string message)>(sp => ReorderAsync(sp, entryId, newIndex, ct), ct);

    /// <inheritdoc />
    public Task<(bool success, string message)> MoveToEndAsync(int entryId, CancellationToken ct = default)
        => uow.ExecuteAsync<(bool success, string message)>(sp => ReorderAsync(sp, entryId, int.MaxValue, ct), ct);

    /// <summary>Moves a Waiting entry to <paramref name="newIndex"/> (clamped); resets Ready of the moved entry only.</summary>
    private async Task<(bool success, string message)> ReorderAsync(IServiceProvider sp, int entryId, int newIndex, CancellationToken ct)
    {
        var entries = sp.GetRequiredService<IQueueEntryRepository>();
        var entry = await entries.GetByIdAsync(entryId, ct);
        if (entry is null)
            return (false, EntryNotFoundMessage);
        if (entry.Status != QueueEntryStatus.Waiting)
            return (false, NotMovableMessage);

        var ev = await sp.GetRequiredService<IEventRepository>().GetByIdAsync(entry.EventId, ct);
        if (ev is null)
            return (false, EventNotFoundMessage);
        if (ev.Status == EventStatus.Finished)
            return (false, EventFinishedMessage);

        var all = await entries.GetByEventAsync(entry.EventId, ct);
        var waiting = all.Where(e => e.Status == QueueEntryStatus.Waiting).OrderBy(e => e.Position).ToList();
        var oldIndex = waiting.FindIndex(e => e.Id == entry.Id);
        var target = Math.Clamp(newIndex, 0, waiting.Count - 1);
        if (target == oldIndex)
            return (true, string.Empty);

        undoService.Capture(ev.Id, UndoActionKind.Move, waiting.Select(CloneForUndo).ToList());

        entry = waiting[oldIndex]; // the list instance, so the update holds one instance per Id
        waiting.RemoveAt(oldIndex);
        waiting.Insert(target, entry);
        for (var i = 0; i < waiting.Count; i++)
            waiting[i].Position = i;
        entry.IsReady = false;
        await entries.UpdateRangeAsync(waiting, ct);

        return (true, string.Empty);
    }
}
