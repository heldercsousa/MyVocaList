using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.ReadModels;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Domain.UnitOfWork;
using MyVocaList.Services;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

public class QueueUndoServiceTests
{
    private const int EventId = 7;
    private readonly Mock<IQueueEntryRepository> _entries = new();
    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<IServiceScopeFactory> _factory = new();
    private readonly List<QueueEntry> _all = [];
    private Event _event;
    private int _scopesCreated;
    private int _scopesDisposed;
    private readonly QueueUndoService _sut;

    public QueueUndoServiceTests()
    {
        _event = NewEvent(EventStatus.Started);
        _events.Setup(r => r.GetByIdAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync(() => _event);
        _entries.Setup(r => r.GetByEventAsync(EventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _all.OrderBy(e => e.Position).ToList());
        _entries.Setup(r => r.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => _all.FirstOrDefault(e => e.Id == id));
        _entries.Setup(r => r.UpdateRangeAsync(It.IsAny<IEnumerable<QueueEntry>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _entries.Setup(r => r.DeleteRangeAsync(It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
            .Callback((IEnumerable<int> ids, CancellationToken _) => _all.RemoveAll(e => ids.Contains(e.Id)))
            .Returns(Task.CompletedTask);

        var provider = new FakeProvider();
        provider.Add(_entries.Object);
        provider.Add(_events.Object);
        provider.Add<IUnitOfWork>(new PassthroughUnitOfWork(provider));
        _factory.Setup(f => f.CreateScope()).Returns(() =>
        {
            _scopesCreated++;
            var scope = new Mock<IServiceScope>();
            scope.SetupGet(s => s.ServiceProvider).Returns(provider);
            scope.Setup(s => s.Dispose()).Callback(() => _scopesDisposed++);
            return scope.Object;
        });
        _sut = new QueueUndoService(_factory.Object);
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

    private static QueueEntry Snap(QueueEntry e, int? position = null, QueueEntryStatus? status = null) => new()
    {
        Id = e.Id, EventId = e.EventId, PersonId = e.PersonId, Position = position ?? e.Position,
        Status = status ?? e.Status, IsReady = e.IsReady, Round = e.Round,
        PerformanceStartTime = e.PerformanceStartTime, PerformancePausedSeconds = e.PerformancePausedSeconds,
        Event = e.Event, Person = e.Person,
    };

    // [AC] REQ-QUEUE-38: only the most recent undoable action is kept (one level, replacing any earlier one)
    [Fact]
    public async Task Capture_ReplacesEarlierTarget_OneLevel()
    {
        var e = Add(1, QueueEntryStatus.Waiting, 9);
        _sut.Capture(EventId, UndoActionKind.Move, [Snap(e, position: 0)]);
        _sut.Capture(EventId, UndoActionKind.Remove, [Snap(e, position: 3)]);

        var (success, _) = await _sut.UndoAsync(EventId);

        Assert.True(success);
        Assert.Equal(3, e.Position);
        Assert.False(_sut.CanUndo(EventId));
        Assert.False((await _sut.UndoAsync(EventId)).success);
    }

    // [AC] REQ-QUEUE-38: Ready tick and song change are not undoable and do not replace or clear the undo target
    [Fact]
    public async Task Capture_ReadyTickAndSongChangeAndLifecycle_DoNotReplaceOrClearTarget()
    {
        var first = Add(1, QueueEntryStatus.Waiting, 0);
        Add(2, QueueEntryStatus.Waiting, 1);
        _sut.Capture(EventId, UndoActionKind.Move, [Snap(first, position: 5)]);
        var queue = new QueueService(PassthroughUnitOfWork.Over(_entries, _events), _sut);

        await queue.SetReadyAsync(1, true);
        await queue.SetSongAsync(2, null);

        Assert.True(_sut.CanUndo(EventId));
        var (success, _) = await _sut.UndoAsync(EventId);
        Assert.True(success);
        Assert.Equal(5, first.Position);
    }

    // [AC] REQ-QUEUE-39a: Undo of a Finish while Paused is rejected with "Resume the event first"
    [Fact]
    public async Task UndoFinish_WhilePaused_Rejected_ResumeTheEventFirst()
    {
        _event = NewEvent(EventStatus.Paused);
        var done = Add(1, QueueEntryStatus.Done, 0);
        _sut.Capture(EventId, UndoActionKind.Finish, [Snap(done, status: QueueEntryStatus.Singing)], [50]);

        var (success, message) = await _sut.UndoAsync(EventId);

        Assert.False(success);
        Assert.Equal("Resume the event first", message);
        Assert.Equal(QueueEntryStatus.Done, done.Status);
        Assert.True(_sut.CanUndo(EventId));
    }

    // [AC] REQ-QUEUE-39a: Undo of an Absent of the Now Singing entry while Paused is rejected
    [Fact]
    public async Task UndoAbsentOfSinging_WhilePaused_Rejected()
    {
        _event = NewEvent(EventStatus.Paused);
        var absent = Add(1, QueueEntryStatus.Absent, 0);
        _sut.Capture(EventId, UndoActionKind.Absent, [Snap(absent, status: QueueEntryStatus.Singing)]);

        var (success, message) = await _sut.UndoAsync(EventId);

        Assert.False(success);
        Assert.Equal("Resume the event first", message);
        Assert.Equal(QueueEntryStatus.Absent, absent.Status);
    }

    // [AC] REQ-QUEUE-39a: other undos (a move) are allowed while Paused
    [Fact]
    public async Task UndoMove_WhilePaused_Allowed()
    {
        _event = NewEvent(EventStatus.Paused);
        var e = Add(1, QueueEntryStatus.Waiting, 4);
        _sut.Capture(EventId, UndoActionKind.Move, [Snap(e, position: 0)]);

        var (success, _) = await _sut.UndoAsync(EventId);

        Assert.True(success);
        Assert.Equal(0, e.Position);
    }

    // [AC] REQ-QUEUE-39b: a new service instance (app restart) has no undo target
    [Fact]
    public void NewServiceInstance_CanUndoFalse()
    {
        var e = Add(1, QueueEntryStatus.Waiting, 0);
        _sut.Capture(EventId, UndoActionKind.Move, [Snap(e)]);
        Assert.True(_sut.CanUndo(EventId));

        var restarted = new QueueUndoService(_factory.Object);

        Assert.False(restarted.CanUndo(EventId));
    }

    // [AC] REQ-QUEUE-40: when the event becomes Finished the undo target is cleared
    [Fact]
    public void Clear_OnEventFinished_RemovesTarget()
    {
        var e = Add(1, QueueEntryStatus.Waiting, 0);
        _sut.Capture(EventId, UndoActionKind.Move, [Snap(e)]);
        _sut.Capture(EventId + 1, UndoActionKind.Move, [Snap(e)]);

        _sut.Clear(EventId);

        Assert.False(_sut.CanUndo(EventId));
        Assert.True(_sut.CanUndo(EventId + 1));
    }

    // [AC] REQ-QUEUE-39: the singleton holds no captive scoped dependency: one scope per call, disposed after it
    [Fact]
    public async Task UndoService_ResolvesScopedRepositoriesPerCall_NoCaptiveDependency()
    {
        var e = Add(1, QueueEntryStatus.Waiting, 4);
        _sut.Capture(EventId, UndoActionKind.Move, [Snap(e, position: 0)]);
        Assert.Equal(0, _scopesCreated);

        await _sut.UndoAsync(EventId);
        _sut.Capture(EventId, UndoActionKind.Move, [Snap(e, position: 2)]);
        await _sut.UndoAsync(EventId);

        Assert.Equal(2, _scopesCreated);
        Assert.Equal(2, _scopesDisposed);
    }

    // [AC] REQ-QUEUE-38a: a move with extendsPrevious=false is its own unit and does not join an earlier Finish
    [Fact]
    public async Task MoveToEndOfNext3_ExtendsPreviousFalse_IsItsOwnUnit()
    {
        var singer = Add(1, QueueEntryStatus.Done, 0);
        var waiting = Add(2, QueueEntryStatus.Waiting, 5);
        Add(50, QueueEntryStatus.Waiting, 6);
        _sut.Capture(EventId, UndoActionKind.Finish, [Snap(singer, status: QueueEntryStatus.Singing)], [50]);
        _sut.Capture(EventId, UndoActionKind.Move, [Snap(waiting, position: 1)], null, extendsPrevious: false);

        await _sut.UndoAsync(EventId);

        Assert.Equal(1, waiting.Position);
        Assert.Equal(QueueEntryStatus.Done, singer.Status);
        _entries.Verify(r => r.DeleteRangeAsync(It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.False(_sut.CanUndo(EventId));
    }

    // [AC] REQ-QUEUE-38a: cancelling the Ready-check after a Finish captures nothing, so Undo reverts only the Finish
    [Fact]
    public async Task FinishThenCancelReadyCheck_UndoRevertsOnlyFinish()
    {
        var singer = Add(1, QueueEntryStatus.Done, 0);
        Add(2, QueueEntryStatus.Waiting, 0);
        Add(50, QueueEntryStatus.Waiting, 1, round: 2);
        _sut.Capture(EventId, UndoActionKind.Finish, [Snap(singer, status: QueueEntryStatus.Singing)], [50]);

        var (success, _) = await _sut.UndoAsync(EventId);

        Assert.True(success);
        Assert.Equal(QueueEntryStatus.Singing, singer.Status);
        Assert.DoesNotContain(_all, e => e.Id == 50);
        Assert.Equal(0, _all.Single(e => e.Id == 2).Position);
    }

    private sealed class FakeProvider : IServiceProvider
    {
        private readonly Dictionary<Type, object> _services = [];

        public void Add<T>(T instance) where T : notnull => _services[typeof(T)] = instance;

        public object? GetService(Type serviceType)
            => _services.TryGetValue(serviceType, out var s) ? s : null;
    }
}
