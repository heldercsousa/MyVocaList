using Microsoft.Extensions.DependencyInjection;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.ReadModels;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Domain.UnitOfWork;

namespace MyVocaList.Services;

/// <inheritdoc />
public partial class QueueService(IUnitOfWork uow, IQueueUndoService undoService) : IQueueService
{
    internal const string AlreadyInQueueMessage = "Already in the queue";
    internal const string EventFinishedMessage = "The event is finished";
    internal const string EventNotFoundMessage = "Event not found";
    internal const string PersonNotFoundMessage = "Person not found";
    internal const string SongNotFoundMessage = "Song not found";
    internal const string SongNotAllowedMessage = "A song can only be set on a waiting or singing entry";
    internal const string NotSingingMessage = "Only the singing entry can be finished";

    #region Add singer

    /// <inheritdoc />
    public Task<(bool success, string message, QueueEntry? entity)> AddSingerAsync(int eventId, int personId, CancellationToken ct = default)
        => uow.ExecuteAsync<(bool success, string message, QueueEntry? entity)>(async sp =>
        {
            var person = await sp.GetRequiredService<IPersonService>().GetPersonByIdAsync(personId, ct);
            if (person is null)
                return (false, PersonNotFoundMessage, null);

            return await AppendEntryAsync(sp, eventId, person, ct);
        }, ct);

    /// <inheritdoc />
    public Task<(bool success, string message, QueueEntry? entity)> AddNewSingerAsync(int eventId, string name, CancellationToken ct = default)
        => uow.ExecuteAsync<(bool success, string message, QueueEntry? entity)>(async sp =>
        {
            var (created, message, person) = await sp.GetRequiredService<IPersonService>().CreatePersonAsync(name, cancellationToken: ct);
            if (!created || person is null)
                return (false, message, null);

            return await AppendEntryAsync(sp, eventId, person, ct);
        }, ct);

    private async Task<(bool success, string message, QueueEntry? entity)> AppendEntryAsync(
        IServiceProvider sp, int eventId, Person person, CancellationToken ct)
    {
        var events = sp.GetRequiredService<IEventRepository>();
        var entries = sp.GetRequiredService<IQueueEntryRepository>();

        var ev = await events.GetByIdAsync(eventId, ct);
        if (ev is null)
            return (false, EventNotFoundMessage, null);
        if (ev.Status == EventStatus.Finished)
            return (false, EventFinishedMessage, null);

        var existing = await entries.GetByEventAsync(eventId, ct);
        if (existing.Any(e => e.PersonId == person.Id
                              && e.Status is QueueEntryStatus.Waiting or QueueEntryStatus.Singing))
            return (false, AlreadyInQueueMessage, null);

        var round = await entries.GetMaxRoundAsync(eventId, person.Id, ct) + 1;
        var entry = new QueueEntry
        {
            EventId = eventId,
            PersonId = person.Id,
            Position = existing.Count(e => e.Status == QueueEntryStatus.Waiting),
            Status = QueueEntryStatus.Waiting,
            Round = round,
            Event = ev,
            Person = person,
        };

        var added = await entries.AddAsync(entry, ct);
        await uow.FlushAsync(ct); // materialise the store-generated id before Capture
        undoService.Capture(eventId, UndoActionKind.Add, [], [added.Id]);

        return (true, string.Empty, added);
    }

    #endregion

    #region Finish, Absent, Remove

    /// <inheritdoc />
    public Task<(bool success, string message, PromotionResult? result)> FinishSingerAsync(int entryId, CancellationToken ct = default)
        => uow.ExecuteAsync<(bool success, string message, PromotionResult? result)>(async sp =>
        {
            var entries = sp.GetRequiredService<IQueueEntryRepository>();
            var entry = await entries.GetByIdAsync(entryId, ct);
            if (entry is null)
                return (false, EntryNotFoundMessage, null);
            if (entry.Status != QueueEntryStatus.Singing)
                return (false, NotSingingMessage, null);

            var ev = await sp.GetRequiredService<IEventRepository>().GetByIdAsync(entry.EventId, ct);
            if (ev is null)
                return (false, EventNotFoundMessage, null);
            if (ev.Status == EventStatus.Paused)
                return BlockedResult(ResumeFirstMessage);

            var before = new List<QueueEntry> { CloneForUndo(entry) };
            CloseEntry(entry, QueueEntryStatus.Done, withDuration: true);

            var all = await entries.GetByEventAsync(entry.EventId, ct);
            var next = await entries.AddAsync(new QueueEntry
            {
                EventId = entry.EventId,
                PersonId = entry.PersonId,
                Position = all.Count(e => e.Status == QueueEntryStatus.Waiting),
                Status = QueueEntryStatus.Waiting,
                Round = await entries.GetMaxRoundAsync(entry.EventId, entry.PersonId, ct) + 1,
                Event = ev,
                Person = entry.Person,
            }, ct);
            await entries.UpdateRangeAsync([entry], ct);
            await uow.FlushAsync(ct); // materialise the store-generated id before Capture
            undoService.Capture(ev.Id, UndoActionKind.Finish, before, [next.Id]);

            return await PromoteFirstWaitingAsync(sp, ev, ct, [entry, next]);
        }, ct);

    /// <inheritdoc />
    public Task<(bool success, string message, PromotionResult? result)> MarkAbsentAsync(int entryId, CancellationToken ct = default)
        => uow.ExecuteAsync<(bool success, string message, PromotionResult? result)>(async sp =>
        {
            var entries = sp.GetRequiredService<IQueueEntryRepository>();
            var entry = await entries.GetByIdAsync(entryId, ct);
            if (entry is null)
                return (false, EntryNotFoundMessage, null);

            var ev = await sp.GetRequiredService<IEventRepository>().GetByIdAsync(entry.EventId, ct);
            if (ev is null)
                return (false, EventNotFoundMessage, null);
            if (ev.Status == EventStatus.Finished)
                return (false, EventFinishedMessage, null);

            if (entry.Status == QueueEntryStatus.Singing)
            {
                if (ev.Status == EventStatus.Paused)
                    return BlockedResult(ResumeFirstMessage);

                undoService.Capture(ev.Id, UndoActionKind.Absent, [CloneForUndo(entry)]);
                CloseEntry(entry, QueueEntryStatus.Absent, withDuration: false);
                await entries.UpdateRangeAsync([entry], ct);
                return await PromoteFirstWaitingAsync(sp, ev, ct, [entry]);
            }

            if (entry.Status != QueueEntryStatus.Waiting)
                return (false, NotWaitingMessage, null);

            await LeaveWaitingAsync(entries, entry, QueueEntryStatus.Absent, UndoActionKind.Absent, ct);
            return (true, string.Empty, new PromotionResult(PromotionOutcome.NothingToPromote, null, null, null));
        }, ct);

    /// <inheritdoc />
    public Task<(bool success, string message)> RemoveAsync(int entryId, CancellationToken ct = default)
        => uow.ExecuteAsync<(bool success, string message)>(async sp =>
        {
            var entries = sp.GetRequiredService<IQueueEntryRepository>();
            var entry = await entries.GetByIdAsync(entryId, ct);
            if (entry is null)
                return (false, EntryNotFoundMessage);
            if (entry.Status != QueueEntryStatus.Waiting)
                return (false, NotWaitingMessage);

            await LeaveWaitingAsync(entries, entry, QueueEntryStatus.Removed, UndoActionKind.Remove, ct);
            return (true, string.Empty);
        }, ct);

    /// <summary>Moves a Waiting entry to a terminal status, closes the position gap and captures the undo unit.</summary>
    private async Task LeaveWaitingAsync(
        IQueueEntryRepository entries, QueueEntry entry, QueueEntryStatus status, UndoActionKind kind, CancellationToken ct)
    {
        var all = await entries.GetByEventAsync(entry.EventId, ct);
        var waiting = all.Where(e => e.Status == QueueEntryStatus.Waiting).OrderBy(e => e.Position).ToList();
        undoService.Capture(entry.EventId, kind, waiting.Select(CloneForUndo).ToList());

        entry = waiting.First(e => e.Id == entry.Id); // the list instance, so the update holds one instance per Id
        waiting.Remove(entry);
        entry.Status = status;
        entry.IsReady = false;
        for (var i = 0; i < waiting.Count; i++)
            waiting[i].Position = i;
        await entries.UpdateRangeAsync(waiting.Append(entry), ct);
    }

    private static void CloseEntry(QueueEntry entry, QueueEntryStatus status, bool withDuration)
    {
        var end = DateTime.UtcNow;
        entry.Status = status;
        entry.PerformanceEndTime = end;
        if (withDuration)
        {
            var start = entry.PerformanceStartTime ?? end;
            entry.PerformanceDurationSeconds = Math.Max(0, (int)(end - start).TotalSeconds - entry.PerformancePausedSeconds);
        }
    }

    private static (bool success, string message, PromotionResult? result) BlockedResult(string message)
        => (true, message, new PromotionResult(PromotionOutcome.Blocked, null, null, message));

    #endregion

    #region Song per entry

    /// <inheritdoc />
    public Task<(bool success, string message)> SetSongAsync(int entryId, int? songId, CancellationToken ct = default)
        => uow.ExecuteAsync<(bool success, string message)>(async sp =>
        {
            var entries = sp.GetRequiredService<IQueueEntryRepository>();
            var entry = await entries.GetByIdAsync(entryId, ct);
            if (entry is null)
                return (false, EntryNotFoundMessage);
            if (entry.Status is not (QueueEntryStatus.Waiting or QueueEntryStatus.Singing))
                return (false, SongNotAllowedMessage);

            var ev = await sp.GetRequiredService<IEventRepository>().GetByIdAsync(entry.EventId, ct);
            if (ev is null)
                return (false, EventNotFoundMessage);
            if (ev.Status == EventStatus.Finished)
                return (false, EventFinishedMessage);

            if (songId is not null && await sp.GetRequiredService<ISongRepository>().GetByIdAsync(songId.Value, ct) is null)
                return (false, SongNotFoundMessage);

            entry.SongId = songId;
            await entries.UpdateRangeAsync([entry], ct);
            return (true, string.Empty);
        }, ct);

    #endregion

    #region Stubs (replaced by T-039)

    /// <inheritdoc />
    public Task<QueueSnapshot> GetSnapshotAsync(int eventId, DateTime now, CancellationToken ct = default)
        => throw new NotImplementedException();

    #endregion
}
