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

public class QueueServiceOrderingTests
{
    private const int EventId = 7;
    private readonly Mock<IQueueEntryRepository> _entries = new();
    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<IQueueUndoService> _undo = new();
    private readonly QueueService _sut;
    private readonly Event _event = new() { Id = EventId, Name = "E", Status = EventStatus.Started, Venue = new Venue { Name = "V" } };
    private readonly List<QueueEntry> _all = [];

    public QueueServiceOrderingTests()
    {
        _events.Setup(r => r.GetByIdAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync(() => _event);
        _entries.Setup(r => r.GetByEventAsync(EventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _all.OrderBy(e => e.Position).ToList());
        _entries.Setup(r => r.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => _all.FirstOrDefault(e => e.Id == id));
        _sut = new QueueService(PassthroughUnitOfWork.Over(_entries, _events), _undo.Object);
    }

    private QueueEntry Add(int id, int position, QueueEntryStatus status = QueueEntryStatus.Waiting, bool ready = false)
    {
        var e = new QueueEntry
        {
            Id = id, EventId = EventId, PersonId = id, Status = status, Position = position, IsReady = ready,
            Event = _event, Person = new Person { Id = id, FullName = $"P{id}" },
        };
        _all.Add(e);
        return e;
    }

    private List<QueueEntry> Five() => Enumerable.Range(1, 5).Select(i => Add(i, i - 1)).ToList();

    private List<int> Order() =>
        _all.Where(e => e.Status == QueueEntryStatus.Waiting).OrderBy(e => e.Position).Select(e => e.Id).ToList();

    // [AC] REQ-QUEUE-32: drop reorders the Waiting entries; REQ-QUEUE-33: the new order is persisted
    [Fact]
    public async Task MoveAsync_ToIndex_ReordersWaitingContiguously_PersistsPositions()
    {
        Five();

        var (success, _) = await _sut.MoveAsync(4, 1);

        Assert.True(success);
        Assert.Equal([1, 4, 2, 3, 5], Order());
        Assert.Equal([0, 1, 2, 3, 4], _all.OrderBy(e => e.Id).Select(e => e.Position).Order().ToList());
        _entries.Verify(r => r.UpdateRangeAsync(It.IsAny<IEnumerable<QueueEntry>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    // [AC] REQ-QUEUE-31: a reorder resets Ready of the moved entry only
    [Fact]
    public async Task MoveAsync_ResetsReadyOfMovedEntryOnly()
    {
        var list = Five();
        foreach (var e in list) e.IsReady = true;

        await _sut.MoveAsync(2, 3);

        Assert.False(list[1].IsReady);
        Assert.All(list.Where(e => e.Id != 2), e => Assert.True(e.IsReady));
    }

    // [AC] REQ-QUEUE-31: a shift caused by another entry leaving the list does not reset Ready
    [Fact]
    public async Task MoveAsync_OtherEntryLeavesList_DoesNotResetReady()
    {
        var list = Five();
        list[2].IsReady = true;

        await _sut.RemoveAsync(1);

        Assert.True(list[2].IsReady);
        Assert.Equal(1, list[2].Position);
    }

    // [AC] REQ-QUEUE-32: Singing, Done and Absent entries cannot be moved
    [Fact]
    public async Task MoveAsync_SingingDoneAbsentEntry_Rejected()
    {
        Five();
        Add(9, 0, QueueEntryStatus.Singing);
        Add(10, 0, QueueEntryStatus.Done);
        Add(11, 0, QueueEntryStatus.Absent);

        foreach (var id in new[] { 9, 10, 11 })
            Assert.False((await _sut.MoveAsync(id, 2)).success);

        Assert.Equal([1, 2, 3, 4, 5], Order());
        _undo.Verify(u => u.Capture(It.IsAny<int>(), It.IsAny<UndoActionKind>(), It.IsAny<IReadOnlyList<QueueEntry>>(),
            It.IsAny<IReadOnlyList<int>?>(), It.IsAny<bool>()), Times.Never);
    }

    // [AC] REQ-QUEUE-32a: Move up on the first row changes nothing
    [Fact]
    public async Task MoveAsync_UpOneAtFirst_NoChange()
    {
        Five();

        var (success, _) = await _sut.MoveAsync(1, -1);

        Assert.True(success);
        Assert.Equal([1, 2, 3, 4, 5], Order());
    }

    // [AC] REQ-QUEUE-32b: Move down on the last row changes nothing
    [Fact]
    public async Task MoveAsync_DownOneAtLast_NoChange()
    {
        Five();

        var (success, _) = await _sut.MoveAsync(5, 5);

        Assert.True(success);
        Assert.Equal([1, 2, 3, 4, 5], Order());
    }

    // [AC] REQ-QUEUE-32c: Move to end puts the entry last and resets Ready; REQ-QUEUE-42 shares the rule
    [Fact]
    public async Task MoveToEndAsync_MovesLast_ResetsReady()
    {
        var list = Five();
        list[1].IsReady = true;

        var (success, _) = await _sut.MoveToEndAsync(2);

        Assert.True(success);
        Assert.Equal([1, 3, 4, 5, 2], Order());
        Assert.False(list[1].IsReady);
    }

    // [AC] REQ-QUEUE-42a: Move to end with one Waiting entry is a no-op and creates no undo target
    [Fact]
    public async Task MoveToEndAsync_SingleWaiting_NoOp_NoUndoCaptured()
    {
        var only = Add(1, 0, ready: true);

        var (success, _) = await _sut.MoveToEndAsync(1);

        Assert.True(success);
        Assert.True(only.IsReady);
        _entries.Verify(r => r.UpdateRangeAsync(It.IsAny<IEnumerable<QueueEntry>>(), It.IsAny<CancellationToken>()), Times.Never);
        _undo.Verify(u => u.Capture(It.IsAny<int>(), It.IsAny<UndoActionKind>(), It.IsAny<IReadOnlyList<QueueEntry>>(),
            It.IsAny<IReadOnlyList<int>?>(), It.IsAny<bool>()), Times.Never);
    }

    // [AC] REQ-QUEUE-38: a reorder captures an undo unit of kind Move with the prior state
    [Fact]
    public async Task MoveAsync_CapturesUndoMove()
    {
        Five();

        await _sut.MoveAsync(5, 0);

        _undo.Verify(u => u.Capture(EventId, UndoActionKind.Move,
            It.Is<IReadOnlyList<QueueEntry>>(b => b.Select(x => x.Id).SequenceEqual(new[] { 1, 2, 3, 4, 5 })),
            It.IsAny<IReadOnlyList<int>?>(), It.IsAny<bool>()), Times.Once);
    }

    // [AC] REQ-QUEUE-33: positions stay contiguous 0..n-1 after every move
    [Theory]
    [InlineData(1, 4)]
    [InlineData(5, 0)]
    [InlineData(3, 3)]
    [InlineData(2, 99)]
    public async Task MoveAsync_PositionsStayContiguous(int entryId, int newIndex)
    {
        Five();

        var (success, _) = await _sut.MoveAsync(entryId, newIndex);

        Assert.True(success);
        Assert.Equal([0, 1, 2, 3, 4], _all.Select(e => e.Position).Order().ToList());
    }
}
