using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.ReadModels;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Domain.UnitOfWork;

namespace MyVocaList.Services;

/// <inheritdoc />
/// <remarks>Singleton holding one in-memory undo unit per event (lost on restart, REQ-QUEUE-39b). It keeps no scoped
/// dependency: every <see cref="UndoAsync"/> creates a scope through <see cref="IServiceScopeFactory"/> and resolves the
/// repositories inside it.</remarks>
public sealed class QueueUndoService(IServiceScopeFactory scopeFactory) : IQueueUndoService
{
    internal const string NothingToUndoMessage = "Nothing to undo";
    internal const string ResumeFirstMessage = "Resume the event first";
    internal const string EventNotFoundMessage = "Event not found";
    internal const string EventFinishedMessage = "The event is finished";

    private readonly ConcurrentDictionary<int, UndoUnit> _units = new();

    /// <inheritdoc />
    public void Capture(int eventId, UndoActionKind kind, IReadOnlyList<QueueEntry> before,
                        IReadOnlyList<int>? createdEntryIds = null, bool extendsPrevious = false)
    {
        var snapshots = before.Select(EntrySnapshot.From).ToList();
        var created = createdEntryIds?.ToList() ?? [];
        _units.AddOrUpdate(
            eventId,
            _ => new UndoUnit(kind, snapshots, created),
            (_, existing) => extendsPrevious
                ? existing.Extend(snapshots, created)
                : new UndoUnit(kind, snapshots, created));
    }

    /// <inheritdoc />
    public bool CanUndo(int eventId) => _units.ContainsKey(eventId);

    /// <inheritdoc />
    public void Clear(int eventId) => _units.TryRemove(eventId, out _);

    /// <inheritdoc />
    public async Task<(bool success, string message)> UndoAsync(int eventId, CancellationToken ct = default)
    {
        if (!_units.TryGetValue(eventId, out var unit))
            return (false, NothingToUndoMessage);

        await using var scope = scopeFactory.CreateAsyncScope();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var result = await uow.ExecuteAsync<(bool success, string message)>(sp => RevertAsync(sp, eventId, unit, ct), ct);

        if (result.success)
            _units.TryRemove(new KeyValuePair<int, UndoUnit>(eventId, unit));
        return result;
    }

    private static async Task<(bool success, string message)> RevertAsync(
        IServiceProvider sp, int eventId, UndoUnit unit, CancellationToken ct)
    {
        var ev = await sp.GetRequiredService<IEventRepository>().GetByIdAsync(eventId, ct);
        if (ev is null)
            return (false, EventNotFoundMessage);
        if (ev.Status == EventStatus.Finished)
            return (false, EventFinishedMessage);
        if (ev.Status == EventStatus.Paused && unit.RequiresActiveEvent)
            return (false, ResumeFirstMessage);

        var entries = sp.GetRequiredService<IQueueEntryRepository>();
        var all = await entries.GetByEventAsync(eventId, ct);
        var remaining = all.Where(e => !unit.CreatedEntryIds.Contains(e.Id)).ToList();
        if (unit.CreatedEntryIds.Count > 0)
            await entries.DeleteRangeAsync(unit.CreatedEntryIds, ct);

        var touched = new HashSet<QueueEntry>();
        var snapshotIds = unit.Before.Select(s => s.Id).ToHashSet();
        foreach (var snapshot in unit.Before)
        {
            var current = remaining.FirstOrDefault(e => e.Id == snapshot.Id);
            if (current is null)
                continue;
            snapshot.RestoreInto(current);
            touched.Add(current);
        }

        // Finish / Absent of the Now Singing entry: whoever got promoted afterwards is not in the snapshot and returns to
        // the head of the Waiting list.
        if (unit.RevertsPromotion)
        {
            foreach (var promoted in remaining.Where(e => e.Status == QueueEntryStatus.Singing && !snapshotIds.Contains(e.Id)))
            {
                promoted.Status = QueueEntryStatus.Waiting;
                promoted.PerformanceStartTime = null;
                promoted.PerformancePausedSeconds = 0;
                promoted.Position = -1;
                touched.Add(promoted);
            }
        }

        // Close position gaps only where the undo itself opened one: a deleted Add entry or a reverted promotion.
        if (unit.CreatedEntryIds.Count > 0 || unit.RevertsPromotion)
            CloseGaps(remaining, touched);

        await entries.UpdateRangeAsync(touched, ct);
        return (true, string.Empty);
    }

    private static void CloseGaps(List<QueueEntry> remaining, HashSet<QueueEntry> touched)
    {
        var waiting = remaining.Where(e => e.Status == QueueEntryStatus.Waiting).OrderBy(e => e.Position).ToList();
        for (var i = 0; i < waiting.Count; i++)
        {
            if (waiting[i].Position != i)
            {
                waiting[i].Position = i;
                touched.Add(waiting[i]);
            }
        }
    }

    /// <summary>The pre-action state of the entries touched by the last undoable action(s).</summary>
    private sealed record UndoUnit(UndoActionKind Kind, IReadOnlyList<EntrySnapshot> Before, IReadOnlyList<int> CreatedEntryIds)
    {
        /// <summary>Finish and Absent of the Now Singing entry need a running event to be reverted (REQ-QUEUE-39a).</summary>
        public bool RequiresActiveEvent => RevertsPromotion;

        public bool RevertsPromotion => Kind == UndoActionKind.Finish
            || (Kind == UndoActionKind.Absent && Before.Any(s => s.Status == QueueEntryStatus.Singing));

        /// <summary>Joins a follow-up action (Finish + move, REQ-QUEUE-38a): the earlier state wins per entry.</summary>
        public UndoUnit Extend(IReadOnlyList<EntrySnapshot> more, IReadOnlyList<int> moreCreated)
        {
            var known = Before.Select(s => s.Id).ToHashSet();
            return this with
            {
                Before = [.. Before, .. more.Where(s => !known.Contains(s.Id))],
                CreatedEntryIds = [.. CreatedEntryIds, .. moreCreated.Except(CreatedEntryIds)],
            };
        }
    }

    /// <summary>Copy of the restorable fields; the song is deliberately absent so a later song change survives Undo.</summary>
    private sealed record EntrySnapshot(
        int Id, int Position, QueueEntryStatus Status, DateTime? PerformanceStartTime, DateTime? PerformanceEndTime,
        int Round, bool IsReady, int PerformancePausedSeconds, int? PerformanceDurationSeconds)
    {
        public static EntrySnapshot From(QueueEntry e) => new(
            e.Id, e.Position, e.Status, e.PerformanceStartTime, e.PerformanceEndTime, e.Round, e.IsReady,
            e.PerformancePausedSeconds, e.PerformanceDurationSeconds);

        public void RestoreInto(QueueEntry e)
        {
            e.Position = Position;
            e.Status = Status;
            e.PerformanceStartTime = PerformanceStartTime;
            e.PerformanceEndTime = PerformanceEndTime;
            e.Round = Round;
            e.IsReady = IsReady;
            e.PerformancePausedSeconds = PerformancePausedSeconds;
            e.PerformanceDurationSeconds = PerformanceDurationSeconds;
        }
    }
}
