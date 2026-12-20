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

public class QueueServiceAddTests
{
    private const int EventId = 7;
    private readonly Mock<IQueueEntryRepository> _entries = new();
    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<IPersonService> _persons = new();
    private readonly Mock<IQueueUndoService> _undo = new();
    private readonly QueueService _sut;
    private Event _event = null!;

    public QueueServiceAddTests()
    {
        _event = NewEvent(EventStatus.Started);
        _events.Setup(r => r.GetByIdAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync(() => _event);
        _entries.Setup(r => r.GetByEventAsync(EventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<QueueEntry>());
        _entries.Setup(r => r.AddAsync(It.IsAny<QueueEntry>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((QueueEntry e, CancellationToken _) => { e.Id = 100; return e; });
        _sut = new QueueService(PassthroughUnitOfWork.Over(_entries, _events, _persons), _undo.Object);
    }

    private static Event NewEvent(EventStatus status) =>
        new() { Id = EventId, Name = "E", Status = status, Venue = new Venue { Name = "V" } };

    private static Person NewPerson(int id) => new() { Id = id, FullName = $"P{id}" };

    private void GivenPerson(int id) =>
        _persons.Setup(p => p.GetPersonByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(NewPerson(id));

    private void GivenEntries(params QueueEntry[] entries) =>
        _entries.Setup(r => r.GetByEventAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync(entries.ToList());

    private static QueueEntry Entry(int person, QueueEntryStatus status, int position = 0) =>
        new() { Id = 50 + position, EventId = EventId, PersonId = person, Status = status, Position = position,
                Event = NewEvent(EventStatus.Started), Person = NewPerson(person) };

    // [AC] REQ-QUEUE-26: append a Waiting entry at the end of the queue; REQ-QUEUE-19a covers round 1 for a first entry
    [Fact]
    public async Task AddSingerAsync_NewPerson_AppendsWaitingAtEnd_Round1()
    {
        GivenPerson(1);
        GivenEntries(Entry(2, QueueEntryStatus.Waiting, 0), Entry(3, QueueEntryStatus.Waiting, 1));
        _entries.Setup(r => r.GetMaxRoundAsync(EventId, 1, It.IsAny<CancellationToken>())).ReturnsAsync(0);

        var (success, _, entity) = await _sut.AddSingerAsync(EventId, 1);

        Assert.True(success);
        Assert.Equal(QueueEntryStatus.Waiting, entity!.Status);
        Assert.Equal(2, entity.Position);
        Assert.Equal(1, entity.Round);
    }

    // [AC] REQ-QUEUE-19a: re-add after a Done entry gets highest previous round + 1
    [Fact]
    public async Task AddSingerAsync_PersonWithDoneRound1_GetsRound2()
    {
        GivenPerson(1);
        GivenEntries(Entry(1, QueueEntryStatus.Done));
        _entries.Setup(r => r.GetMaxRoundAsync(EventId, 1, It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var (success, _, entity) = await _sut.AddSingerAsync(EventId, 1);

        Assert.True(success);
        Assert.Equal(2, entity!.Round);
    }

    // [AC] REQ-QUEUE-19a: a Removed round 2 still counts toward the next round
    [Fact]
    public async Task AddSingerAsync_PersonWithRemovedRound2_GetsRound3()
    {
        GivenPerson(1);
        GivenEntries(Entry(1, QueueEntryStatus.Removed));
        _entries.Setup(r => r.GetMaxRoundAsync(EventId, 1, It.IsAny<CancellationToken>())).ReturnsAsync(2);

        var (success, _, entity) = await _sut.AddSingerAsync(EventId, 1);

        Assert.True(success);
        Assert.Equal(3, entity!.Round);
    }

    // [AC] REQ-QUEUE-27a: Waiting or Singing person is rejected with "Already in the queue"
    [Theory]
    [InlineData(QueueEntryStatus.Waiting)]
    [InlineData(QueueEntryStatus.Singing)]
    public async Task AddSingerAsync_AlreadyWaitingOrSinging_Fails_AlreadyInTheQueue(QueueEntryStatus status)
    {
        GivenPerson(1);
        GivenEntries(Entry(1, status));

        var (success, message, entity) = await _sut.AddSingerAsync(EventId, 1);

        Assert.False(success);
        Assert.Equal("Already in the queue", message);
        Assert.Null(entity);
        _entries.Verify(r => r.AddAsync(It.IsAny<QueueEntry>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // [AC] REQ-QUEUE-26: add is refused when the event is Finished (requirements table: event not Finished)
    [Fact]
    public async Task AddSingerAsync_FinishedEvent_Fails_EventIsFinished()
    {
        GivenPerson(1);
        _event = NewEvent(EventStatus.Finished);

        var (success, message, _) = await _sut.AddSingerAsync(EventId, 1);

        Assert.False(success);
        Assert.Equal("The event is finished", message);
        _entries.Verify(r => r.AddAsync(It.IsAny<QueueEntry>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // [AC] REQ-QUEUE-38: Add is captured for Undo with the created entry id
    [Fact]
    public async Task AddSingerAsync_CapturesUndoAdd()
    {
        GivenPerson(1);
        _entries.Setup(r => r.GetMaxRoundAsync(EventId, 1, It.IsAny<CancellationToken>())).ReturnsAsync(0);

        await _sut.AddSingerAsync(EventId, 1);

        _undo.Verify(u => u.Capture(EventId, UndoActionKind.Add, It.IsAny<IReadOnlyList<QueueEntry>>(),
            It.Is<IReadOnlyList<int>>(ids => ids.Count == 1 && ids[0] == 100), false), Times.Once);
    }

    // [AC] REQ-QUEUE-27: create the person with the typed name and append the entry in the same step
    [Fact]
    public async Task AddNewSingerAsync_CreatesPersonThenEntry_SameStep()
    {
        _persons.Setup(p => p.CreatePersonAsync("Ana", null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "", NewPerson(9)));
        _entries.Setup(r => r.GetMaxRoundAsync(EventId, 9, It.IsAny<CancellationToken>())).ReturnsAsync(0);

        var (success, _, entity) = await _sut.AddNewSingerAsync(EventId, "Ana");

        Assert.True(success);
        Assert.Equal(9, entity!.PersonId);
        _persons.Verify(p => p.CreatePersonAsync("Ana", null, null, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    // [AC] REQ-QUEUE-27: a validation failure returns the message and creates no entry
    [Fact]
    public async Task AddNewSingerAsync_PersonValidationFails_ReturnsMessage_NoEntry()
    {
        _persons.Setup(p => p.CreatePersonAsync("A", null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, "Name is too short", (Person?)null));

        var (success, message, entity) = await _sut.AddNewSingerAsync(EventId, "A");

        Assert.False(success);
        Assert.Equal("Name is too short", message);
        Assert.Null(entity);
        _entries.Verify(r => r.AddAsync(It.IsAny<QueueEntry>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // [AC] REQ-QUEUE-26: adding while the event is Paused is allowed (REQ-QUEUE-07a)
    [Fact]
    public async Task AddNewSingerAsync_Paused_Allowed()
    {
        _event = NewEvent(EventStatus.Paused);
        _persons.Setup(p => p.CreatePersonAsync("Ana", null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "", NewPerson(9)));
        _entries.Setup(r => r.GetMaxRoundAsync(EventId, 9, It.IsAny<CancellationToken>())).ReturnsAsync(0);

        var (success, _, _) = await _sut.AddNewSingerAsync(EventId, "Ana");

        Assert.True(success);
    }
}
