using Microsoft.Extensions.DependencyInjection;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.ReadModels;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.ServicesInterfaces;

namespace MyVocaList.Services;

public partial class QueueService
{
    private readonly IQueueEstimateService _estimate = estimateService ?? new QueueEstimateService();

    /// <inheritdoc />
    public Task<QueueSnapshot> GetSnapshotAsync(int eventId, DateTime now, CancellationToken ct = default)
        => uow.ExecuteReadAsync(async sp =>
        {
            var ev = await sp.GetRequiredService<IEventRepository>().GetByIdAsync(eventId, ct);
            if (ev is null)
                return EmptySnapshot(eventId);

            var all = await sp.GetRequiredService<IQueueEntryRepository>().GetByEventAsync(eventId, ct);
            var singing = all.FirstOrDefault(e => e.Status == QueueEntryStatus.Singing);
            var waiting = all.Where(e => e.Status == QueueEntryStatus.Waiting).OrderBy(e => e.Position).ToList();
            var done = all.Where(e => e.Status == QueueEntryStatus.Done)
                .OrderBy(e => e.PerformanceEndTime).ThenBy(e => e.Id).ToList();
            var absent = all.Where(e => e.Status == QueueEntryStatus.Absent).OrderBy(e => e.Id).ToList();

            var round = singing?.Round ?? (waiting.Count > 0 ? waiting.Min(e => e.Round) : 1);

            return new QueueSnapshot(
                ev.Id, ev.Status, round,
                singing is null ? null : ToView(singing),
                waiting.Select(ToView).ToList(), done.Select(ToView).ToList(), absent.Select(ToView).ToList(),
                waiting.Count, done.Count, absent.Count,
                ElapsedOf(ev, now), EstimateOf(ev, singing, waiting.Count, done, now),
                undoService.CanUndo(eventId));
        }, ct);

    private static QueueSnapshot EmptySnapshot(int eventId)
        => new(eventId, EventStatus.Created, 1, null, [], [], [], 0, 0, 0, TimeSpan.Zero, null, false);

    /// <summary>Elapsed event time: derived from persisted timestamps; frozen while Paused and once Finished.</summary>
    private static TimeSpan ElapsedOf(Event ev, DateTime now)
    {
        if (ev.ActualStartTime is not { } start)
            return TimeSpan.Zero;

        var end = ev.Status switch
        {
            EventStatus.Finished => ev.ActualEndTime ?? now,
            EventStatus.Paused => ev.PausedAt ?? now,
            _ => now,
        };
        var elapsed = end - start - TimeSpan.FromSeconds(ev.AccumulatedPausedSeconds);
        return elapsed < TimeSpan.Zero ? TimeSpan.Zero : elapsed;
    }

    private DateTime? EstimateOf(Event ev, QueueEntry? singing, int waitingCount, List<QueueEntry> done, DateTime now)
    {
        if (ev.Status is not (EventStatus.Started or EventStatus.Paused))
            return null;

        var durations = done.Where(e => e.PerformanceDurationSeconds.HasValue)
            .Select(e => e.PerformanceDurationSeconds!.Value).ToList();
        var input = new EstimateInput(ev.Status, ev.PausedAt, waitingCount, singing is not null,
            singing?.PerformanceStartTime, singing?.PerformancePausedSeconds ?? 0, durations);
        return _estimate.GetEstimate(input, now);
    }

    private static QueueEntryView ToView(QueueEntry e)
        => new(e.Id, e.PersonId, e.Person.FullName, e.Round, e.Position, e.IsReady, e.SongId,
            e.Song?.Title, e.Song?.OriginalArtist?.Name, e.PerformanceStartTime,
            e.PerformanceDurationSeconds is { } s ? TimeSpan.FromSeconds(s) : null,
            e.PerformancePausedSeconds);
}
