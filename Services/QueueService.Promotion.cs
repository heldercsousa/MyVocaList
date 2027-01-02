using Microsoft.Extensions.DependencyInjection;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.ReadModels;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.ServicesInterfaces;

namespace MyVocaList.Services;

public partial class QueueService
{
    internal const string ResumeFirstMessage = "Resume the event first";
    internal const string StartEventFirstMessage = "Start the event first";
    internal const string SomeoneSingingMessage = "Someone is already singing";
    internal const string EntryNotFoundMessage = "Entry not found";
    internal const string NotWaitingMessage = "Only a waiting entry can be changed";
    internal const string NotNextSingerMessage = "Only the next singer can be marked ready";

    #region Promotion and Ready-check

    /// <inheritdoc />
    public Task<(bool success, string message, PromotionResult? result)> PromoteNextAsync(int eventId, CancellationToken ct = default)
        => uow.ExecuteAsync<(bool success, string message, PromotionResult? result)>(async sp =>
        {
            var ev = await sp.GetRequiredService<IEventRepository>().GetByIdAsync(eventId, ct);
            if (ev is null)
                return (false, EventNotFoundMessage, null);

            var promoted = await PromoteFirstWaitingAsync(sp, ev, ct);
            if (promoted.result?.Outcome == PromotionOutcome.Promoted)
                undoService.Clear(eventId); // REQ-QUEUE-38: a manual promotion is not undoable and drops the earlier target
            return promoted;
        }, ct);

    /// <inheritdoc />
    public Task<(bool success, string message, PromotionResult? result)> MoveToEndOfNext3Async(
        int entryId, bool extendsPrevious = false, CancellationToken ct = default)
        => uow.ExecuteAsync<(bool success, string message, PromotionResult? result)>(async sp =>
        {
            var entries = sp.GetRequiredService<IQueueEntryRepository>();
            var entry = await entries.GetByIdAsync(entryId, ct);
            if (entry is null)
                return (false, EntryNotFoundMessage, null);
            if (entry.Status != QueueEntryStatus.Waiting)
                return (false, NotWaitingMessage, null);

            var ev = await sp.GetRequiredService<IEventRepository>().GetByIdAsync(entry.EventId, ct);
            if (ev is null)
                return (false, EventNotFoundMessage, null);

            var all = await entries.GetByEventAsync(entry.EventId, ct);
            var waiting = all.Where(e => e.Status == QueueEntryStatus.Waiting).OrderBy(e => e.Position).ToList();
            entry = waiting.FirstOrDefault(e => e.Id == entry.Id) ?? entry; // one instance per Id in the update below
            if (waiting.Count <= 1)
                return (true, string.Empty, new PromotionResult(PromotionOutcome.NothingToMove, null, null, null));

            var blocked = CheckPromotable(ev, all);
            if (blocked is not null)
                return blocked.Value;

            undoService.Capture(ev.Id, UndoActionKind.Move, waiting.Select(CloneForUndo).ToList(), null, extendsPrevious);

            waiting.Remove(entry);
            waiting.Insert(Math.Min(2, waiting.Count), entry);
            for (var i = 0; i < waiting.Count; i++)
                waiting[i].Position = i;
            entry.IsReady = false;
            await entries.UpdateRangeAsync(waiting, ct);

            return await PromoteFirstWaitingAsync(sp, ev, ct, waiting);
        }, ct);

    /// <inheritdoc />
    public Task<(bool success, string message, PromotionResult? result)> StartNotReadyAsync(
        int entryId, bool extendsPrevious = false, CancellationToken ct = default)
        => uow.ExecuteAsync<(bool success, string message, PromotionResult? result)>(async sp =>
        {
            var entries = sp.GetRequiredService<IQueueEntryRepository>();
            var entry = await entries.GetByIdAsync(entryId, ct);
            if (entry is null)
                return (false, EntryNotFoundMessage, null);
            if (entry.Status != QueueEntryStatus.Waiting)
                return (false, NotWaitingMessage, null);

            var ev = await sp.GetRequiredService<IEventRepository>().GetByIdAsync(entry.EventId, ct);
            if (ev is null)
                return (false, EventNotFoundMessage, null);

            var all = await entries.GetByEventAsync(entry.EventId, ct);
            var blocked = CheckPromotable(ev, all);
            if (blocked is not null)
                return blocked.Value;

            var waiting = all.Where(e => e.Status == QueueEntryStatus.Waiting).OrderBy(e => e.Position).ToList();
            if (waiting.FirstOrDefault()?.Id != entry.Id)
                return (false, NotNextSingerMessage, null);

            var before = waiting.Select(CloneForUndo).ToList(); // not Ready, original positions
            waiting[0].IsReady = true;
            var promoted = await PromoteFirstWaitingAsync(sp, ev, ct, waiting);

            if (extendsPrevious)
                undoService.Capture(ev.Id, UndoActionKind.Move, before, null, extendsPrevious: true);
            else
                undoService.Clear(ev.Id); // REQ-QUEUE-38b: a manual promotion is not undoable
            return promoted;
        }, ct);

    /// <inheritdoc />
    public Task<(bool success, string message)> SetReadyAsync(int entryId, bool isReady, CancellationToken ct = default)
        => uow.ExecuteAsync<(bool success, string message)>(async sp =>
        {
            var entries = sp.GetRequiredService<IQueueEntryRepository>();
            var entry = await entries.GetByIdAsync(entryId, ct);
            if (entry is null)
                return (false, EntryNotFoundMessage);

            var all = await entries.GetByEventAsync(entry.EventId, ct);
            var first = all.Where(e => e.Status == QueueEntryStatus.Waiting).OrderBy(e => e.Position).FirstOrDefault();
            if (first is null || first.Id != entry.Id)
                return (false, NotNextSingerMessage);

            entry.IsReady = isReady;
            await entries.UpdateRangeAsync([entry], ct);
            return (true, string.Empty);
        }, ct);

    /// <summary>Promotes the first Waiting entry when Ready, else reports the Ready-check decision; reused by Finish/Absent.</summary>
    internal async Task<(bool success, string message, PromotionResult? result)> PromoteFirstWaitingAsync(
        IServiceProvider sp, Event ev, CancellationToken ct, IReadOnlyCollection<QueueEntry>? pending = null)
    {
        var entries = sp.GetRequiredService<IQueueEntryRepository>();
        var all = WithPending(await entries.GetByEventAsync(ev.Id, ct), pending);

        var blocked = CheckPromotable(ev, all);
        if (blocked is not null)
            return blocked.Value;

        var waiting = all.Where(e => e.Status == QueueEntryStatus.Waiting).OrderBy(e => e.Position).ToList();
        if (waiting.Count == 0)
            return (true, string.Empty, new PromotionResult(PromotionOutcome.NothingToPromote, null, null, null));

        var first = waiting[0];
        if (!first.IsReady)
            return (true, string.Empty, new PromotionResult(PromotionOutcome.NeedsReadyDecision, null, first.Id, null));

        first.Status = QueueEntryStatus.Singing;
        first.PerformanceStartTime = DateTime.UtcNow;
        first.PerformancePausedSeconds = 0;
        waiting.RemoveAt(0);
        for (var i = 0; i < waiting.Count; i++)
            waiting[i].Position = i;
        await entries.UpdateRangeAsync(waiting.Append(first), ct);

        return (true, string.Empty, new PromotionResult(PromotionOutcome.Promoted, first.Id, null, null));
    }

    /// <summary>
    /// Replaces rows re-read from the store with the instances this unit of work already changed or tracks (matched by
    /// Id). Repositories are NoTracking, so a re-read returns new instances: they would carry stale values (the changes
    /// are not saved yet) and updating them would clash with the tracked instances of the same key.
    /// </summary>
    private static List<QueueEntry> WithPending(IReadOnlyList<QueueEntry> loaded, IReadOnlyCollection<QueueEntry>? pending)
        => pending is null or { Count: 0 }
            ? [.. loaded]
            : [.. loaded.Select(e => pending.FirstOrDefault(p => p.Id == e.Id) ?? e)];

    private static (bool success, string message, PromotionResult? result)? CheckPromotable(
        Event ev, IReadOnlyList<QueueEntry> all)
    {
        if (ev.Status == EventStatus.Paused)
            return (true, ResumeFirstMessage, new PromotionResult(PromotionOutcome.Blocked, null, null, ResumeFirstMessage));
        if (ev.Status != EventStatus.Started)
            return (true, StartEventFirstMessage, new PromotionResult(PromotionOutcome.Blocked, null, null, StartEventFirstMessage));
        if (all.Any(e => e.Status == QueueEntryStatus.Singing))
            return (false, SomeoneSingingMessage, null);
        return null;
    }

    private static QueueEntry CloneForUndo(QueueEntry e) => new()
    {
        Id = e.Id, EventId = e.EventId, PersonId = e.PersonId, SongId = e.SongId, Position = e.Position,
        Status = e.Status, PerformanceStartTime = e.PerformanceStartTime, PerformanceEndTime = e.PerformanceEndTime,
        Round = e.Round, IsReady = e.IsReady, PerformancePausedSeconds = e.PerformancePausedSeconds,
        PerformanceDurationSeconds = e.PerformanceDurationSeconds, CreatedAt = e.CreatedAt, ModifiedAt = e.ModifiedAt,
        Event = e.Event, Person = e.Person, Song = e.Song,
    };

    #endregion
}
