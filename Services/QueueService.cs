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

    #region Stubs (replaced by T-033..T-036 and T-039)

    /// <inheritdoc />
    public Task<(bool success, string message, PromotionResult? result)> PromoteNextAsync(int eventId, CancellationToken ct = default)
        => throw new NotImplementedException();

    /// <inheritdoc />
    public Task<(bool success, string message, PromotionResult? result)> FinishSingerAsync(int entryId, CancellationToken ct = default)
        => throw new NotImplementedException();

    /// <inheritdoc />
    public Task<(bool success, string message, PromotionResult? result)> MarkAbsentAsync(int entryId, CancellationToken ct = default)
        => throw new NotImplementedException();

    /// <inheritdoc />
    public Task<(bool success, string message, PromotionResult? result)> MoveToEndOfNext3Async(int entryId, bool extendsPrevious = false, CancellationToken ct = default)
        => throw new NotImplementedException();

    /// <inheritdoc />
    public Task<(bool success, string message)> RemoveAsync(int entryId, CancellationToken ct = default)
        => throw new NotImplementedException();

    /// <inheritdoc />
    public Task<(bool success, string message)> MoveAsync(int entryId, int newIndex, CancellationToken ct = default)
        => throw new NotImplementedException();

    /// <inheritdoc />
    public Task<(bool success, string message)> MoveToEndAsync(int entryId, CancellationToken ct = default)
        => throw new NotImplementedException();

    /// <inheritdoc />
    public Task<(bool success, string message)> SetReadyAsync(int entryId, bool isReady, CancellationToken ct = default)
        => throw new NotImplementedException();

    /// <inheritdoc />
    public Task<(bool success, string message)> SetSongAsync(int entryId, int? songId, CancellationToken ct = default)
        => throw new NotImplementedException();

    /// <inheritdoc />
    public Task<QueueSnapshot> GetSnapshotAsync(int eventId, DateTime now, CancellationToken ct = default)
        => throw new NotImplementedException();

    #endregion
}
