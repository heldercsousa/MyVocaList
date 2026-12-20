using Moq;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.ReadModels;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Services;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

public class QueueServiceFinishAbsentTests
{
    private const int EventId = 7;
    private readonly Mock<IQueueEntryRepository> _entries = new();
    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<IQueueUndoService> _undo = new();
    private readonly QueueService _sut;
    private Event _event;
    private readonly List<QueueEntry> _all = [];
    private int _nextId = 100;

    public QueueServiceFinishAbsentTests()
    {
        _event = NewEvent(EventStatus.Started);
        _events.Setup(r => r.GetByIdAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync(() => _event);
        _entries.Setup(r => r.GetByEventAsync(EventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _all.OrderBy(e => e.Position).ToList());
        _entries.Setup(r => r.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => _all.FirstOrDefault(e => e.Id == id));
        _entries.Setup(r => r.GetMaxRoundAsync(EventId, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int _, int personId, CancellationToken _) =>
                _all.Where(e => e.PersonId == personId).Select(e => e.Round).DefaultIfEmpty(0).Max());
        _entries.Setup(r => r.AddAsync(It.IsAny<QueueEntry>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((QueueEntry e, CancellationToken _) => { e.Id = _nextId++; _all.Add(e); return e; });
        _sut = new QueueService(PassthroughUnitOfWork.Over(_entries, _events), _undo.Object);
    }

    private static Event NewEvent(EventStatus status) =>
        new() { Id = EventId, Name = "E", Status = status, Venue = new Venue { Name = "V" } };

    private QueueEntry Add(int id, QueueEntryStatus status, int position, bool ready = false, int round = 1)
    {
        var e = new QueueEntry
        {
            Id = id, EventId = EventId, PersonId = id, Status = status, Position = position, IsReady = ready,
            Round = round, Event = _event, Person = new Person { Id = id, FullName = $"P{id}" },
        };
        _all.Add(e);
        return e;
    }

    private QueueEntry Singing(int id, int pausedSeconds = 0)
    {
        var e = Add(id, QueueEntryStatus.Singing, 0);
        e.PerformanceStartTime = DateTime.UtcNow.AddSeconds(-100);
        e.PerformancePausedSeconds = pausedSeconds;
        return e;
    }

    // [AC] REQ-QUEUE-18: Finish marks Done with duration and appends a Round+1 Waiting entry without a song, not Ready
    [Fact]
    public async Task FinishSingerAsync_Singing_MarksDoneWithDuration_AppendsRoundPlusOneWaiting_NoSong_NotReady()
    {
        var singer = Singing(1, pausedSeconds: 10);
        singer.SongId = 5;
        Add(2, QueueEntryStatus.Waiting, 0);

        var (success, _, _) = await _sut.FinishSingerAsync(1);

        Assert.True(success);
        Assert.Equal(QueueEntryStatus.Done, singer.Status);
        Assert.NotNull(singer.PerformanceEndTime);
        Assert.InRange(singer.PerformanceDurationSeconds!.Value, 85, 95);
        var appended = _all.Single(e => e.Id >= 100);
        Assert.Equal(1, appended.PersonId);
        Assert.Equal(2, appended.Round);
        Assert.Equal(QueueEntryStatus.Waiting, appended.Status);
        Assert.Null(appended.SongId);
        Assert.False(appended.IsReady);
        Assert.Equal(1, appended.Position);
    }

    // [AC] REQ-QUEUE-35: a singer can be finished without a song
    [Fact]
    public async Task FinishSingerAsync_WithoutSong_Works()
    {
        var singer = Singing(1);
        Assert.Null(singer.SongId);

        var (success, _, _) = await _sut.FinishSingerAsync(1);

        Assert.True(success);
        Assert.Equal(QueueEntryStatus.Done, singer.Status);
    }

    // [AC] REQ-QUEUE-28: Finish promotes the next Ready entry
    [Fact]
    public async Task FinishSingerAsync_NextReady_ReturnsPromoted()
    {
        Singing(1);
        var next = Add(2, QueueEntryStatus.Waiting, 0, ready: true);

        var (success, _, result) = await _sut.FinishSingerAsync(1);

        Assert.True(success);
        Assert.Equal(PromotionOutcome.Promoted, result!.Outcome);
        Assert.Equal(2, result.PromotedEntryId);
        Assert.Equal(QueueEntryStatus.Singing, next.Status);
    }

    // [AC] REQ-QUEUE-30: a not-Ready next entry returns NeedsReadyDecision; REQ-QUEUE-30a: Done and the appended entry stay
    [Fact]
    public async Task FinishSingerAsync_NextNotReady_ReturnsNeedsReadyDecision_DoneAndAppendedStay()
    {
        var singer = Singing(1);
        Add(2, QueueEntryStatus.Waiting, 0);

        var (_, _, result) = await _sut.FinishSingerAsync(1);

        Assert.Equal(PromotionOutcome.NeedsReadyDecision, result!.Outcome);
        Assert.Equal(2, result.CandidateEntryId);
        Assert.Equal(QueueEntryStatus.Done, singer.Status);
        Assert.Single(_all, e => e.Id >= 100);
    }

    // [AC] REQ-QUEUE-07a: Finish while the event is Paused is Blocked and changes nothing
    [Fact]
    public async Task FinishSingerAsync_EventPaused_ReturnsBlocked_ResumeTheEventFirst()
    {
        _event = NewEvent(EventStatus.Paused);
        var singer = Singing(1);

        var (_, _, result) = await _sut.FinishSingerAsync(1);

        Assert.Equal(PromotionOutcome.Blocked, result!.Outcome);
        Assert.Equal("Resume the event first", result.Message);
        Assert.Equal(QueueEntryStatus.Singing, singer.Status);
        Assert.Single(_all);
    }

    // [AC] REQ-QUEUE-18: Finish on an already Done entry appends nothing and captures nothing (double-tap)
    [Fact]
    public async Task FinishSingerAsync_CalledTwice_AppendsExactlyOneWaitingEntry()
    {
        Singing(1);

        var first = await _sut.FinishSingerAsync(1);
        var second = await _sut.FinishSingerAsync(1);

        Assert.True(first.success);
        Assert.False(second.success);
        Assert.Single(_all, e => e.Id >= 100);
        _undo.Verify(u => u.Capture(EventId, UndoActionKind.Finish, It.IsAny<IReadOnlyList<QueueEntry>>(),
            It.IsAny<IReadOnlyList<int>?>(), It.IsAny<bool>()), Times.Once);
    }

    // [AC] REQ-QUEUE-38: Finish captures an undo unit with the created entry id
    [Fact]
    public async Task FinishSingerAsync_CapturesUndoFinish_WithCreatedEntryId()
    {
        Singing(1);

        await _sut.FinishSingerAsync(1);

        var createdId = _all.Single(e => e.Id >= 100).Id;
        _undo.Verify(u => u.Capture(EventId, UndoActionKind.Finish,
            It.Is<IReadOnlyList<QueueEntry>>(b => b.Any(x => x.Id == 1 && x.Status == QueueEntryStatus.Singing)),
            It.Is<IReadOnlyList<int>?>(ids => ids != null && ids.SequenceEqual(new[] { createdId })), false), Times.Once);
    }

    // [AC] REQ-QUEUE-30b: the only singer's new entry needs a decision, and Move-to-end then moves nothing
    [Fact]
    public async Task FinishSingerAsync_OnlySingerInEvent_ReturnsNeedsReadyDecisionThenNothingToMove()
    {
        Singing(1);

        var (_, _, result) = await _sut.FinishSingerAsync(1);

        Assert.Equal(PromotionOutcome.NeedsReadyDecision, result!.Outcome);
        var candidate = result.CandidateEntryId!.Value;
        var (_, _, moved) = await _sut.MoveToEndOfNext3Async(candidate);
        Assert.Equal(PromotionOutcome.NothingToMove, moved!.Outcome);
    }

    // [AC] REQ-QUEUE-21: absent on the Singing entry marks Absent, appends no entry and promotes the next
    [Fact]
    public async Task MarkAbsentAsync_Singing_MarksAbsent_NoReturnEntry_PromotesNext()
    {
        var singer = Singing(1);
        var next = Add(2, QueueEntryStatus.Waiting, 0, ready: true);

        var (success, _, result) = await _sut.MarkAbsentAsync(1);

        Assert.True(success);
        Assert.Equal(QueueEntryStatus.Absent, singer.Status);
        Assert.Equal(2, _all.Count);
        Assert.Equal(PromotionOutcome.Promoted, result!.Outcome);
        Assert.Equal(QueueEntryStatus.Singing, next.Status);
    }

    // [AC] REQ-QUEUE-07a: absent on the Singing entry while Paused is Blocked
    [Fact]
    public async Task MarkAbsentAsync_SingingPaused_Blocked()
    {
        _event = NewEvent(EventStatus.Paused);
        var singer = Singing(1);

        var (_, _, result) = await _sut.MarkAbsentAsync(1);

        Assert.Equal(PromotionOutcome.Blocked, result!.Outcome);
        Assert.Equal(QueueEntryStatus.Singing, singer.Status);
    }

    // [AC] REQ-QUEUE-42: absent on a Waiting row marks it Absent and promotes nobody
    [Fact]
    public async Task MarkAbsentAsync_WaitingRow_MarksAbsent_ReturnsNothingToPromote_NoPromotion()
    {
        var waiting = Add(1, QueueEntryStatus.Waiting, 0, ready: true);
        var other = Add(2, QueueEntryStatus.Waiting, 1);

        var (success, _, result) = await _sut.MarkAbsentAsync(1);

        Assert.True(success);
        Assert.Equal(QueueEntryStatus.Absent, waiting.Status);
        Assert.Equal(PromotionOutcome.NothingToPromote, result!.Outcome);
        Assert.Equal(QueueEntryStatus.Waiting, other.Status);
        Assert.Equal(0, other.Position);
    }

    // [AC] REQ-QUEUE-07a: absent on a Waiting row is allowed while Created, Started or Paused
    [Theory]
    [InlineData(EventStatus.Created)]
    [InlineData(EventStatus.Started)]
    [InlineData(EventStatus.Paused)]
    public async Task MarkAbsentAsync_WaitingRowWhileCreatedStartedPaused_Allowed(EventStatus status)
    {
        _event = NewEvent(status);
        var waiting = Add(1, QueueEntryStatus.Waiting, 0);

        var (success, _, _) = await _sut.MarkAbsentAsync(1);

        Assert.True(success);
        Assert.Equal(QueueEntryStatus.Absent, waiting.Status);
    }

    // [AC] REQ-QUEUE-38: Absent captures an undo unit
    [Fact]
    public async Task MarkAbsentAsync_CapturesUndoAbsent()
    {
        Singing(1);

        await _sut.MarkAbsentAsync(1);

        _undo.Verify(u => u.Capture(EventId, UndoActionKind.Absent,
            It.Is<IReadOnlyList<QueueEntry>>(b => b.Any(x => x.Id == 1)),
            It.IsAny<IReadOnlyList<int>?>(), false), Times.Once);
    }

    // [AC] REQ-QUEUE-20: Remove marks a Waiting entry Removed, closes the position gap and appends nothing
    [Fact]
    public async Task RemoveAsync_Waiting_MarksRemoved_ClosesPositionGap_NoNewEntry()
    {
        var a = Add(1, QueueEntryStatus.Waiting, 0);
        var b = Add(2, QueueEntryStatus.Waiting, 1);
        var c = Add(3, QueueEntryStatus.Waiting, 2);

        var (success, _) = await _sut.RemoveAsync(1);

        Assert.True(success);
        Assert.Equal(QueueEntryStatus.Removed, a.Status);
        Assert.Equal(0, b.Position);
        Assert.Equal(1, c.Position);
        Assert.Equal(3, _all.Count);
    }

    // [AC] REQ-QUEUE-20: the Singing entry cannot be removed
    [Fact]
    public async Task RemoveAsync_Singing_Fails()
    {
        var singer = Singing(1);

        var (success, _) = await _sut.RemoveAsync(1);

        Assert.False(success);
        Assert.Equal(QueueEntryStatus.Singing, singer.Status);
    }

    // [AC] REQ-QUEUE-38: Remove captures an undo unit
    [Fact]
    public async Task RemoveAsync_CapturesUndoRemove()
    {
        Add(1, QueueEntryStatus.Waiting, 0);

        await _sut.RemoveAsync(1);

        _undo.Verify(u => u.Capture(EventId, UndoActionKind.Remove,
            It.Is<IReadOnlyList<QueueEntry>>(b => b.Any(x => x.Id == 1 && x.Status == QueueEntryStatus.Waiting)),
            It.IsAny<IReadOnlyList<int>?>(), false), Times.Once);
    }
}
