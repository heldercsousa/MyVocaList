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

public class QueueServicePromotionTests
{
    private const int EventId = 7;
    private readonly Mock<IQueueEntryRepository> _entries = new();
    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<IQueueUndoService> _undo = new();
    private readonly QueueService _sut;
    private Event _event;
    private List<QueueEntry> _all = [];

    public QueueServicePromotionTests()
    {
        _event = NewEvent(EventStatus.Started);
        _events.Setup(r => r.GetByIdAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync(() => _event);
        _entries.Setup(r => r.GetByEventAsync(EventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _all.OrderBy(e => e.Position).ToList());
        _entries.Setup(r => r.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => _all.FirstOrDefault(e => e.Id == id));
        _sut = new QueueService(PassthroughUnitOfWork.Over(_entries, _events), _undo.Object);
    }

    private static Event NewEvent(EventStatus status) =>
        new() { Id = EventId, Name = "E", Status = status, Venue = new Venue { Name = "V" } };

    private QueueEntry Waiting(int id, int position, bool ready = false)
    {
        var e = new QueueEntry
        {
            Id = id, EventId = EventId, PersonId = id, Status = QueueEntryStatus.Waiting, Position = position,
            IsReady = ready, Event = _event, Person = new Person { Id = id, FullName = $"P{id}" },
        };
        _all.Add(e);
        return e;
    }

    private QueueEntry Singing(int id)
    {
        var e = new QueueEntry
        {
            Id = id, EventId = EventId, PersonId = id, Status = QueueEntryStatus.Singing, Position = 0,
            Event = _event, Person = new Person { Id = id, FullName = $"P{id}" },
        };
        _all.Add(e);
        return e;
    }

    private List<int> WaitingOrder() =>
        _all.Where(e => e.Status == QueueEntryStatus.Waiting).OrderBy(e => e.Position).Select(e => e.Id).ToList();

    // [AC] REQ-QUEUE-38: a manual promotion clears the undo target
    [Fact]
    public async Task PromoteNextAsync_Promoted_ClearsUndoTarget()
    {
        Waiting(1, 0, ready: true);

        await _sut.PromoteNextAsync(EventId);

        _undo.Verify(u => u.Clear(EventId), Times.Once);
    }

    // [AC] REQ-QUEUE-38: a promotion that changes nothing leaves the undo target alone
    [Fact]
    public async Task PromoteNextAsync_NeedsReadyDecision_DoesNotClearUndoTarget()
    {
        Waiting(1, 0);

        await _sut.PromoteNextAsync(EventId);

        _undo.Verify(u => u.Clear(It.IsAny<int>()), Times.Never);
    }

    // [AC] REQ-QUEUE-28: promote the first Waiting entry to Singing and start its timer when it is Ready
    [Fact]
    public async Task PromoteNextAsync_FirstReady_PromotesAndStartsTimer()
    {
        var first = Waiting(1, 0, ready: true);
        Waiting(2, 1);

        var (success, _, result) = await _sut.PromoteNextAsync(EventId);

        Assert.True(success);
        Assert.Equal(PromotionOutcome.Promoted, result!.Outcome);
        Assert.Equal(1, result.PromotedEntryId);
        Assert.Equal(QueueEntryStatus.Singing, first.Status);
        Assert.NotNull(first.PerformanceStartTime);
    }

    // [AC] REQ-QUEUE-30: a not-Ready first entry returns NeedsReadyDecision; REQ-QUEUE-30a: nothing changes
    [Fact]
    public async Task PromoteNextAsync_FirstNotReady_ReturnsNeedsReadyDecisionWithCandidate_ChangesNothing()
    {
        var first = Waiting(1, 0);
        Waiting(2, 1);

        var (_, _, result) = await _sut.PromoteNextAsync(EventId);

        Assert.Equal(PromotionOutcome.NeedsReadyDecision, result!.Outcome);
        Assert.Equal(1, result.CandidateEntryId);
        Assert.Equal(QueueEntryStatus.Waiting, first.Status);
        Assert.Null(first.PerformanceStartTime);
        _entries.Verify(r => r.UpdateRangeAsync(It.IsAny<IEnumerable<QueueEntry>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // [AC] REQ-QUEUE-28: no Waiting entry means nobody is promoted
    [Fact]
    public async Task PromoteNextAsync_NoWaiting_ReturnsNothingToPromote()
    {
        var (_, _, result) = await _sut.PromoteNextAsync(EventId);

        Assert.Equal(PromotionOutcome.NothingToPromote, result!.Outcome);
    }

    // [AC] REQ-QUEUE-30: a Paused event blocks promotion (see also REQ-QUEUE-07a)
    [Fact]
    public async Task PromoteNextAsync_EventPaused_ReturnsBlocked_ResumeTheEventFirst()
    {
        _event = NewEvent(EventStatus.Paused);
        Waiting(1, 0, ready: true);

        var (_, _, result) = await _sut.PromoteNextAsync(EventId);

        Assert.Equal(PromotionOutcome.Blocked, result!.Outcome);
        Assert.Equal("Resume the event first", result.Message);
    }

    // [AC] REQ-QUEUE-28: promotion applies only with nobody singing
    [Fact]
    public async Task PromoteNextAsync_SomeoneAlreadySinging_Fails()
    {
        Singing(9);
        Waiting(1, 0, ready: true);

        var (success, _, result) = await _sut.PromoteNextAsync(EventId);

        Assert.False(success);
        Assert.Null(result);
    }

    // [AC] REQ-QUEUE-29: only Next 1 carries the Ready flag
    [Fact]
    public async Task SetReadyAsync_OnlyOnFirstWaiting()
    {
        var first = Waiting(1, 0);
        var second = Waiting(2, 1);

        var refused = await _sut.SetReadyAsync(2, true);
        var accepted = await _sut.SetReadyAsync(1, true);

        Assert.False(refused.success);
        Assert.False(second.IsReady);
        Assert.True(accepted.success);
        Assert.True(first.IsReady);
    }

    // [AC] REQ-QUEUE-30: move to position 3, REQ-QUEUE-31: Ready resets, new first re-evaluated
    [Fact]
    public async Task MoveToEndOfNext3Async_With5Waiting_MovesToPosition3_ResetsReady_ReEvaluatesNewFirst()
    {
        var a = Waiting(1, 0);
        Waiting(2, 1, ready: true);
        Waiting(3, 2);
        Waiting(4, 3);
        Waiting(5, 4);
        a.IsReady = true;

        var (_, _, result) = await _sut.MoveToEndOfNext3Async(1);

        Assert.Equal([3, 1, 4, 5], WaitingOrder()); // entry 2 became first, was Ready, and was promoted
        Assert.False(a.IsReady);
        Assert.Equal(PromotionOutcome.Promoted, result!.Outcome);
        Assert.Equal(2, result.PromotedEntryId);
    }

    // [AC] REQ-QUEUE-30: fewer than 3 Waiting moves to the end
    [Fact]
    public async Task MoveToEndOfNext3Async_With2Waiting_MovesToEnd()
    {
        Waiting(1, 0);
        Waiting(2, 1);

        var (_, _, result) = await _sut.MoveToEndOfNext3Async(1);

        Assert.Equal([2, 1], WaitingOrder());
        Assert.Equal(PromotionOutcome.NeedsReadyDecision, result!.Outcome);
        Assert.Equal(2, result.CandidateEntryId);
    }

    // [AC] REQ-QUEUE-30b: a single not-Ready Waiting entry is a no-op
    [Fact]
    public async Task MoveToEndOfNext3Async_SingleWaitingNotReady_ReturnsNothingToMove_NoChange()
    {
        Waiting(1, 0);

        var (success, _, result) = await _sut.MoveToEndOfNext3Async(1);

        Assert.True(success);
        Assert.Equal(PromotionOutcome.NothingToMove, result!.Outcome);
        Assert.Equal([1], WaitingOrder());
        _entries.Verify(r => r.UpdateRangeAsync(It.IsAny<IEnumerable<QueueEntry>>(), It.IsAny<CancellationToken>()), Times.Never);
        _undo.Verify(u => u.Capture(It.IsAny<int>(), It.IsAny<UndoActionKind>(), It.IsAny<IReadOnlyList<QueueEntry>>(),
            It.IsAny<IReadOnlyList<int>?>(), It.IsAny<bool>()), Times.Never);
    }

    // [AC] REQ-QUEUE-30: chain of not-Ready entries re-evaluates the new first with a changed candidate
    [Fact]
    public async Task MoveToEndOfNext3Async_ChainOfThreeNotReady_ReturnsNeedsReadyDecisionWithChangedCandidate()
    {
        Waiting(1, 0);
        Waiting(2, 1);
        Waiting(3, 2);

        var (_, _, result) = await _sut.MoveToEndOfNext3Async(1);

        Assert.Equal([2, 3, 1], WaitingOrder());
        Assert.Equal(PromotionOutcome.NeedsReadyDecision, result!.Outcome);
        Assert.Equal(2, result.CandidateEntryId);
    }

    // [AC] REQ-QUEUE-30b: the sole entry of a just-finished singer never loops
    [Fact]
    public async Task MoveToEndOfNext3Async_SoleEntryOwnedByJustFinishedSinger_ReturnsNothingToMove()
    {
        _all.Add(new QueueEntry
        {
            Id = 10, EventId = EventId, PersonId = 1, Status = QueueEntryStatus.Done, Round = 1,
            Event = _event, Person = new Person { Id = 1, FullName = "P1" },
        });
        var next = Waiting(11, 0);
        next.PersonId = 1;
        next.Round = 2;

        var (_, _, result) = await _sut.MoveToEndOfNext3Async(11);

        Assert.Equal(PromotionOutcome.NothingToMove, result!.Outcome);
        Assert.Equal([11], WaitingOrder());
    }

    // [AC] REQ-QUEUE-38a: the explicit flag reaches Capture unchanged (true)
    [Fact]
    public async Task MoveToEndOfNext3Async_ExtendsPreviousTrue_CapturesMoveWithExtendsPreviousTrue()
    {
        Waiting(1, 0);
        Waiting(2, 1);

        await _sut.MoveToEndOfNext3Async(1, extendsPrevious: true);

        _undo.Verify(u => u.Capture(EventId, UndoActionKind.Move, It.IsAny<IReadOnlyList<QueueEntry>>(),
            null, true), Times.Once);
    }

    // [AC] REQ-QUEUE-38a: by default a move is its own undo unit
    [Fact]
    public async Task MoveToEndOfNext3Async_Default_CapturesMoveAsNewUnit()
    {
        Waiting(1, 0);
        Waiting(2, 1);

        await _sut.MoveToEndOfNext3Async(1);

        _undo.Verify(u => u.Capture(EventId, UndoActionKind.Move, It.IsAny<IReadOnlyList<QueueEntry>>(),
            null, false), Times.Once);
    }

    // [AC] REQ-QUEUE-30c: Start now marks the next singer Ready and promotes them in one operation
    [Fact]
    public async Task StartNotReadyAsync_FirstNotReady_MarksReadyAndPromotes()
    {
        var first = Waiting(1, 0);
        var second = Waiting(2, 1);

        var (success, message, result) = await _sut.StartNotReadyAsync(1);

        Assert.True(success);
        Assert.Empty(message);
        Assert.Equal(PromotionOutcome.Promoted, result!.Outcome);
        Assert.Equal(1, result.PromotedEntryId);
        Assert.True(first.IsReady);
        Assert.Equal(QueueEntryStatus.Singing, first.Status);
        Assert.NotNull(first.PerformanceStartTime);
        Assert.Equal(0, second.Position);
        _entries.Verify(r => r.UpdateRangeAsync(It.IsAny<IEnumerable<QueueEntry>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    // [AC] REQ-QUEUE-30c: an unknown entry changes nothing and returns a message
    [Fact]
    public async Task StartNotReadyAsync_EntryNotFound_Fails_ChangesNothing()
    {
        var response = await _sut.StartNotReadyAsync(99);

        AssertRefused(response, "Entry not found");
    }

    // [AC] REQ-QUEUE-30c: an entry that is no longer Waiting changes nothing and returns a message
    [Fact]
    public async Task StartNotReadyAsync_EntryNotWaiting_Fails_ChangesNothing()
    {
        Singing(9);

        var response = await _sut.StartNotReadyAsync(9);

        AssertRefused(response, "Only a waiting entry can be changed");
    }

    // [AC] REQ-QUEUE-30c: an entry that is no longer first changes nothing and returns a message
    [Fact]
    public async Task StartNotReadyAsync_NotFirstWaiting_Fails_ChangesNothing()
    {
        Waiting(1, 0);
        var second = Waiting(2, 1);

        var response = await _sut.StartNotReadyAsync(2);

        AssertRefused(response, "Only the next singer can be marked ready");
        Assert.False(second.IsReady);
    }

    // [AC] REQ-QUEUE-30c: with someone already singing nothing changes and a message is returned
    [Fact]
    public async Task StartNotReadyAsync_SomeoneSinging_Fails_ChangesNothing()
    {
        Singing(9);
        var first = Waiting(1, 0);

        var response = await _sut.StartNotReadyAsync(1);

        AssertRefused(response, "Someone is already singing");
        Assert.False(first.IsReady);
    }

    // [AC] REQ-QUEUE-30c: an event that is not Started returns Blocked and changes nothing
    [Theory]
    [InlineData(EventStatus.Paused, "Resume the event first")]
    [InlineData(EventStatus.Created, "Start the event first")]
    public async Task StartNotReadyAsync_EventNotStarted_ReturnsBlocked_ChangesNothing(EventStatus status, string expected)
    {
        _event = NewEvent(status);
        var first = Waiting(1, 0);

        var (success, message, result) = await _sut.StartNotReadyAsync(1);

        Assert.True(success);
        Assert.Equal(expected, message);
        Assert.Equal(PromotionOutcome.Blocked, result!.Outcome);
        Assert.False(first.IsReady);
        Assert.Equal(QueueEntryStatus.Waiting, first.Status);
        AssertNothingPersistedAndUndoUntouched();
    }

    // [AC] REQ-QUEUE-38b: a start from "Start singer" / "Next singer" clears the undo target
    [Fact]
    public async Task StartNotReadyAsync_Default_ClearsUndoTarget()
    {
        Waiting(1, 0);

        await _sut.StartNotReadyAsync(1);

        _undo.Verify(u => u.Clear(EventId), Times.Once);
        _undo.Verify(u => u.Capture(It.IsAny<int>(), It.IsAny<UndoActionKind>(), It.IsAny<IReadOnlyList<QueueEntry>>(),
            It.IsAny<IReadOnlyList<int>?>(), It.IsAny<bool>()), Times.Never);
    }

    // [AC] REQ-QUEUE-38b: a start after Finish or Absent joins that undo unit with the not-Ready state
    [Fact]
    public async Task StartNotReadyAsync_ExtendsPrevious_CapturesNotReadyStateIntoPreviousUnit()
    {
        Waiting(1, 0);
        IReadOnlyList<QueueEntry> before = [];
        _undo.Setup(u => u.Capture(EventId, UndoActionKind.Move, It.IsAny<IReadOnlyList<QueueEntry>>(), null, true))
            .Callback((int _, UndoActionKind _, IReadOnlyList<QueueEntry> b, IReadOnlyList<int>? _, bool _) => before = b);

        await _sut.StartNotReadyAsync(1, extendsPrevious: true);

        var captured = Assert.Single(before);
        Assert.False(captured.IsReady);
        Assert.Equal(QueueEntryStatus.Waiting, captured.Status);
        _undo.Verify(u => u.Clear(It.IsAny<int>()), Times.Never);
    }

    private void AssertRefused((bool success, string message, PromotionResult? result) response, string expected)
    {
        Assert.False(response.success);
        Assert.Equal(expected, response.message);
        Assert.Null(response.result);
        AssertNothingPersistedAndUndoUntouched();
    }

    private void AssertNothingPersistedAndUndoUntouched()
    {
        _entries.Verify(r => r.UpdateRangeAsync(It.IsAny<IEnumerable<QueueEntry>>(), It.IsAny<CancellationToken>()), Times.Never);
        _undo.VerifyNoOtherCalls();
    }
}
