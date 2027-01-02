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

    // [AC] REQ-QUEUE-39a: Undo of a Finish or of an Absent of the Now Singing entry while Paused is rejected with "Resume the event first"
    [Theory]
    [InlineData(UndoActionKind.Finish, QueueEntryStatus.Done, 50)]
    [InlineData(UndoActionKind.Absent, QueueEntryStatus.Absent, null)]
    public async Task UndoOfSingingChange_WhilePaused_Rejected_ResumeTheEventFirst(UndoActionKind kind, QueueEntryStatus status, int? createdEntryId)
    {
        _event = NewEvent(EventStatus.Paused);
        var entry = Add(1, status, 0);
        _sut.Capture(EventId, kind, [Snap(entry, status: QueueEntryStatus.Singing)], createdEntryId is int id ? new[] { id } : null);

        var (success, message) = await _sut.UndoAsync(EventId);

        Assert.False(success);
        Assert.Equal("Resume the event first", message);
        Assert.Equal(status, entry.Status);
        Assert.True(_sut.CanUndo(EventId));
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

    private sealed class FakeProvider : IServiceProvider
    {
        private readonly Dictionary<Type, object> _services = [];

        public void Add<T>(T instance) where T : notnull => _services[typeof(T)] = instance;

        public object? GetService(Type serviceType)
            => _services.TryGetValue(serviceType, out var s) ? s : null;
    }
}
