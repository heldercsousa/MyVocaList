using Moq;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Services;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

public class QueueServiceSnapshotTests
{
    private const int EventId = 7;
    private static readonly DateTime Now = new(2026, 12, 20, 22, 0, 0, DateTimeKind.Utc);
    private readonly Mock<IQueueEntryRepository> _entries = new();
    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<IQueueUndoService> _undo = new();
    private readonly QueueService _sut;
    private readonly Event _event = new() { Id = EventId, Name = "E", Status = EventStatus.Started, Venue = new Venue { Name = "V" } };
    private readonly List<QueueEntry> _all = [];
    private int _nextId = 1;

    public QueueServiceSnapshotTests()
    {
        _event.ActualStartTime = Now.AddMinutes(-60);
        _events.Setup(r => r.GetByIdAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync(() => _event);
        _entries.Setup(r => r.GetByEventAsync(EventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _all.OrderBy(e => e.Position).ToList());
        _entries.Setup(r => r.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => _all.FirstOrDefault(e => e.Id == id));
        _sut = new QueueService(PassthroughUnitOfWork.Over(_entries, _events), _undo.Object, new QueueEstimateService());
    }

    private QueueEntry Add(QueueEntryStatus status, int position, int round = 1, int? durationSeconds = null, DateTime? start = null, int pausedSeconds = 0)
    {
        var id = _nextId++;
        var e = new QueueEntry
        {
            Id = id, EventId = EventId, PersonId = id, Status = status, Position = position, Round = round,
            Event = _event, Person = new Person { Id = id, FullName = $"P{id}" },
            PerformanceStartTime = start ?? (status == QueueEntryStatus.Singing ? Now.AddMinutes(-1) : null),
            PerformanceDurationSeconds = durationSeconds, PerformancePausedSeconds = pausedSeconds,
        };
        _all.Add(e);
        return e;
    }

    // [AC] REQ-QUEUE-11: the header shows waiting, done and absent counts
    [Fact]
    public async Task Snapshot_Header_CountsWaitingDoneAbsent()
    {
        Add(QueueEntryStatus.Singing, 0);
        Add(QueueEntryStatus.Waiting, 0);
        Add(QueueEntryStatus.Waiting, 1);
        Add(QueueEntryStatus.Done, 0, durationSeconds: 100);
        Add(QueueEntryStatus.Absent, 0);
        Add(QueueEntryStatus.Absent, 1);
        Add(QueueEntryStatus.Removed, 0);

        var s = await _sut.GetSnapshotAsync(EventId, Now);

        Assert.Equal(2, s.WaitingCount);
        Assert.Equal(1, s.DoneCount);
        Assert.Equal(2, s.AbsentCount);
        Assert.NotNull(s.NowSinging);
        Assert.Equal(EventStatus.Started, s.Status);
    }

    // [AC] REQ-QUEUE-19: round is the singing round, else the lowest waiting round, else 1
    [Theory]
    [InlineData(true, 3, 2, 3)]
    [InlineData(false, 0, 2, 2)]
    [InlineData(false, 0, 0, 1)]
    public async Task Snapshot_Round_IsNowSingingRound_ElseLowestWaitingRound_Else1(bool singing, int singingRound, int waitingRound, int expected)
    {
        if (singing) Add(QueueEntryStatus.Singing, 0, singingRound);
        if (waitingRound > 0)
        {
            Add(QueueEntryStatus.Waiting, 0, waitingRound + 1);
            Add(QueueEntryStatus.Waiting, 1, waitingRound);
        }

        var s = await _sut.GetSnapshotAsync(EventId, Now);

        Assert.Equal(expected, s.Round);
    }

    // [AC] REQ-QUEUE-11: elapsed = now - start - paused time; zero while Created
    [Fact]
    public async Task Snapshot_Elapsed_NowMinusStartMinusPaused_ZeroWhileCreated()
    {
        _event.AccumulatedPausedSeconds = 600;
        var running = await _sut.GetSnapshotAsync(EventId, Now);
        Assert.Equal(TimeSpan.FromMinutes(50), running.Elapsed);

        _event.Status = EventStatus.Created;
        _event.ActualStartTime = null;
        var created = await _sut.GetSnapshotAsync(EventId, Now);
        Assert.Equal(TimeSpan.Zero, created.Elapsed);
    }

    // [AC] REQ-QUEUE-13: Up Next is in position order; the first 3 are flagged, the rest are Later
    [Fact]
    public async Task Snapshot_UpNext_PositionOrder_First3Flagged_LaterRest()
    {
        for (var i = 4; i >= 0; i--) Add(QueueEntryStatus.Waiting, i);

        var s = await _sut.GetSnapshotAsync(EventId, Now);

        Assert.Equal([0, 1, 2, 3, 4], s.Waiting.Select(w => w.Position));
        Assert.Equal(5, s.Waiting.Count);
        Assert.Equal([5, 4, 3, 2, 1], s.Waiting.Select(w => w.EntryId));
    }

    // [AC] REQ-QUEUE-14: Done and Absent lists carry their entries
    [Fact]
    public async Task Snapshot_DoneAndAbsentLists()
    {
        Add(QueueEntryStatus.Done, 0, durationSeconds: 125);
        Add(QueueEntryStatus.Absent, 0);

        var s = await _sut.GetSnapshotAsync(EventId, Now);

        Assert.Single(s.Done);
        Assert.Equal(TimeSpan.FromSeconds(125), s.Done[0].Duration);
        Assert.Single(s.Absent);
        Assert.Equal("P2", s.Absent[0].PersonName);
    }

    // [AC] REQ-QUEUE-22a: no estimate while fewer than 5 performances are Done
    [Fact]
    public async Task Snapshot_EstimateNullBelowFiveDone()
    {
        for (var i = 0; i < 4; i++) Add(QueueEntryStatus.Done, i, durationSeconds: 100);
        Add(QueueEntryStatus.Waiting, 0);

        var s = await _sut.GetSnapshotAsync(EventId, Now);
        Assert.Null(s.EstimatedCompletion);

        Add(QueueEntryStatus.Done, 4, durationSeconds: 100);
        var withFive = await _sut.GetSnapshotAsync(EventId, Now);
        Assert.Equal(Now.AddSeconds(100), withFive.EstimatedCompletion);
    }

    // [AC] REQ-QUEUE-09: a Finished event shows stats derived from entries and timing, nothing stored
    [Fact]
    public async Task Snapshot_FinishedEvent_ShowsDerivedStats_NothingStored()
    {
        _event.Status = EventStatus.Finished;
        _event.ActualEndTime = Now.AddMinutes(-10);
        _event.AccumulatedPausedSeconds = 300;
        Add(QueueEntryStatus.Done, 0, durationSeconds: 100);
        Add(QueueEntryStatus.Absent, 0);

        var s = await _sut.GetSnapshotAsync(EventId, Now);

        Assert.Equal(EventStatus.Finished, s.Status);
        Assert.Equal(TimeSpan.FromMinutes(45), s.Elapsed);
        Assert.Equal(1, s.DoneCount);
        Assert.Equal(1, s.AbsentCount);
        Assert.Null(s.EstimatedCompletion);
        _entries.Verify(r => r.UpdateRangeAsync(It.IsAny<IEnumerable<QueueEntry>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // [AC] REQ-QUEUE-37: CanUndo mirrors the undo service
    [Fact]
    public async Task Snapshot_CanUndoMirrorsUndoService()
    {
        _undo.Setup(u => u.CanUndo(EventId)).Returns(true);
        Assert.True((await _sut.GetSnapshotAsync(EventId, Now)).CanUndo);

        _undo.Setup(u => u.CanUndo(EventId)).Returns(false);
        Assert.False((await _sut.GetSnapshotAsync(EventId, Now)).CanUndo);
    }

    // [AC] REQ-QUEUE-16: a mutation is reflected by the next snapshot without a refresh
    [Fact]
    public async Task Snapshot_AfterAnyMutation_ReflectsNewCountsWithoutRefresh()
    {
        Add(QueueEntryStatus.Waiting, 0);
        var second = Add(QueueEntryStatus.Waiting, 1);
        Assert.Equal(2, (await _sut.GetSnapshotAsync(EventId, Now)).WaitingCount);

        var (success, _) = await _sut.RemoveAsync(second.Id);

        Assert.True(success);
        var after = await _sut.GetSnapshotAsync(EventId, Now);
        Assert.Equal(1, after.WaitingCount);
    }
}
