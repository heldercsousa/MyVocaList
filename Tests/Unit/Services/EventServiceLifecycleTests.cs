using Microsoft.Extensions.Logging.Abstractions;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Services;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

public class EventServiceLifecycleTests
{
    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<IQueueEntryRepository> _entries = new();
    private readonly Mock<IVenueRepository> _venues = new();
    private readonly EventService _sut;

    public EventServiceLifecycleTests()
    {
        _sut = new EventService(_events.Object, _entries.Object, _venues.Object,
            PassthroughUnitOfWork.Over(_events, _entries, _venues), NullLogger<EventService>.Instance);
    }

    private Event GivenEvent(EventStatus status, Action<Event>? tweak = null)
    {
        var e = new Event { Id = 5, Name = "Night", Status = status, Venue = null! };
        tweak?.Invoke(e);
        _events.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(e);
        return e;
    }

    private QueueEntry GivenEntries(params QueueEntry[] entries)
    {
        _entries.Setup(r => r.GetByEventAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(entries);
        return entries.FirstOrDefault()!;
    }

    private static QueueEntry Entry(int id, QueueEntryStatus status, Action<QueueEntry>? tweak = null)
    {
        var q = new QueueEntry { Id = id, EventId = 5, Status = status, Event = null!, Person = null! };
        tweak?.Invoke(q);
        return q;
    }

    [Fact]
    public async Task StartAsync_Created_SetsStartedAndActualStart_PromotesNobody()
    {
        // [AC] REQ-QUEUE-06: starting a Created event sets Started and ActualStartTime, promotes nobody
        var e = GivenEvent(EventStatus.Created);
        var waiting = Entry(1, QueueEntryStatus.Waiting);
        GivenEntries(waiting);
        _events.Setup(r => r.StartIfNoneRunningAsync(5, It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var (success, _, entity) = await _sut.StartAsync(5);

        Assert.True(success);
        Assert.Equal(EventStatus.Started, entity!.Status);
        Assert.NotNull(entity.ActualStartTime);
        Assert.Equal(QueueEntryStatus.Waiting, waiting.Status);
        _entries.Verify(r => r.UpdateRangeAsync(It.IsAny<IEnumerable<QueueEntry>>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Same(e, entity);
    }

    [Fact]
    public async Task StartAsync_EmptyQueue_Succeeds()
    {
        // [AC] REQ-QUEUE-06: an event with an empty queue can still be started
        GivenEvent(EventStatus.Created);
        GivenEntries();
        _events.Setup(r => r.StartIfNoneRunningAsync(5, It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var (success, _, entity) = await _sut.StartAsync(5);

        Assert.True(success);
        Assert.Equal(EventStatus.Started, entity!.Status);
    }

    [Fact]
    public async Task StartAsync_OtherEventRunning_Fails_AnotherEventIsRunning()
    {
        // [AC] REQ-QUEUE-06a: starting while another event is Started or Paused is refused
        var e = GivenEvent(EventStatus.Created);
        _events.Setup(r => r.StartIfNoneRunningAsync(5, It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var (success, message, _) = await _sut.StartAsync(5);

        Assert.False(success);
        Assert.Equal("Another event is running. End it first.", message);
        Assert.Equal(EventStatus.Created, e.Status);
    }

    [Fact]
    public async Task PauseAsync_Started_SetsPausedAtNow()
    {
        // [AC] REQ-QUEUE-07: pausing a Started event sets Paused and PausedAt to now
        GivenEvent(EventStatus.Started);
        var before = DateTime.UtcNow;

        var (success, _, entity) = await _sut.PauseAsync(5);

        Assert.True(success);
        Assert.Equal(EventStatus.Paused, entity!.Status);
        Assert.InRange(entity.PausedAt!.Value, before, DateTime.UtcNow);
        _events.Verify(r => r.UpdateAsync(entity, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PauseAsync_NotStarted_Fails()
    {
        // [AC] REQ-QUEUE-07: only a Started event can be paused
        var e = GivenEvent(EventStatus.Created);

        var (success, _, _) = await _sut.PauseAsync(5);

        Assert.False(success);
        Assert.Equal(EventStatus.Created, e.Status);
        _events.Verify(r => r.UpdateAsync(It.IsAny<Event>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ResumeAsync_Paused_AddsClosedPauseToAccumulated_AndToSingingEntry()
    {
        // [AC] REQ-QUEUE-08: resuming adds the closed pause to the event total and to the Singing entry
        GivenEvent(EventStatus.Paused, e => e.PausedAt = DateTime.UtcNow.AddSeconds(-90));
        var singing = Entry(1, QueueEntryStatus.Singing);
        GivenEntries(Entry(2, QueueEntryStatus.Waiting), singing);

        var (success, _, entity) = await _sut.ResumeAsync(5);

        Assert.True(success);
        Assert.Equal(EventStatus.Started, entity!.Status);
        Assert.Null(entity.PausedAt);
        Assert.InRange(entity.AccumulatedPausedSeconds, 90, 92);
        Assert.Equal(entity.AccumulatedPausedSeconds, singing.PerformancePausedSeconds);
        _entries.Verify(r => r.UpdateRangeAsync(It.Is<IEnumerable<QueueEntry>>(x => x.Single() == singing), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task FinishAsync_WhileSinging_MarksDoneWithDurationAndAppendsNoEntry()
    {
        // [AC] REQ-QUEUE-09: finishing with someone Singing marks that entry Done with its duration, appends nothing
        var now = DateTime.UtcNow;
        GivenEvent(EventStatus.Started, e => e.ActualStartTime = now.AddMinutes(-60));
        var singing = Entry(1, QueueEntryStatus.Singing, q =>
        {
            q.PerformanceStartTime = now.AddSeconds(-300);
            q.PerformancePausedSeconds = 60;
        });
        GivenEntries(singing);

        var (success, _, entity) = await _sut.FinishAsync(5);

        Assert.True(success);
        Assert.Equal(EventStatus.Finished, entity!.Status);
        Assert.NotNull(entity.ActualEndTime);
        Assert.Equal(QueueEntryStatus.Done, singing.Status);
        Assert.InRange(singing.PerformanceDurationSeconds!.Value, 240, 242);
        _entries.Verify(r => r.AddAsync(It.IsAny<QueueEntry>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task FinishAsync_OpenPause_FoldsIntoAccumulatedAndEntryPaused()
    {
        // [AC] REQ-QUEUE-09: an open pause is folded into the event and entry paused seconds and cleared
        GivenEvent(EventStatus.Paused, e =>
        {
            e.ActualStartTime = DateTime.UtcNow.AddMinutes(-30);
            e.PausedAt = DateTime.UtcNow.AddSeconds(-90);
            e.AccumulatedPausedSeconds = 10;
        });
        var singing = Entry(1, QueueEntryStatus.Singing, q => q.PerformanceStartTime = DateTime.UtcNow.AddMinutes(-10));
        GivenEntries(singing);

        var (success, _, entity) = await _sut.FinishAsync(5);

        Assert.True(success);
        Assert.Null(entity!.PausedAt);
        Assert.InRange(entity.AccumulatedPausedSeconds, 100, 102);
        Assert.InRange(singing.PerformancePausedSeconds, 90, 92);
        Assert.Equal(QueueEntryStatus.Done, singing.Status);
    }

    [Fact]
    public async Task FinishAsync_WaitingEntriesStayWaiting()
    {
        // [AC] REQ-QUEUE-09: Waiting entries stay Waiting when the event ends
        GivenEvent(EventStatus.Started, e => e.ActualStartTime = DateTime.UtcNow.AddMinutes(-5));
        var waiting = Entry(1, QueueEntryStatus.Waiting);
        GivenEntries(waiting);

        var (success, _, _) = await _sut.FinishAsync(5);

        Assert.True(success);
        Assert.Equal(QueueEntryStatus.Waiting, waiting.Status);
        _entries.Verify(r => r.UpdateRangeAsync(It.IsAny<IEnumerable<QueueEntry>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task FinishAsync_StoresNoStats()
    {
        // [AC] REQ-QUEUE-09: no stats are stored; the Done count stays derivable from the entries
        GivenEvent(EventStatus.Started, e => e.ActualStartTime = DateTime.UtcNow.AddMinutes(-5));
        var done = Entry(1, QueueEntryStatus.Done);
        var singing = Entry(2, QueueEntryStatus.Singing, q => q.PerformanceStartTime = DateTime.UtcNow.AddMinutes(-2));
        GivenEntries(done, singing);

        var (success, _, entity) = await _sut.FinishAsync(5);

        Assert.True(success);
        Assert.Equal(2, new[] { done, singing }.Count(q => q.Status == QueueEntryStatus.Done));
        Assert.Equal(EventStatus.Finished, entity!.Status);
    }

    [Theory]
    [InlineData("Pause")]
    [InlineData("Resume")]
    [InlineData("Start")]
    public async Task AnyMutationOnFinishedEvent_IsRejected(string action)
    {
        // [AC] REQ-QUEUE-10: a Finished event rejects every lifecycle mutation
        var e = GivenEvent(EventStatus.Finished);

        var (success, _, _) = action switch
        {
            "Pause" => await _sut.PauseAsync(5),
            "Resume" => await _sut.ResumeAsync(5),
            _ => await _sut.StartAsync(5)
        };

        Assert.False(success);
        Assert.Equal(EventStatus.Finished, e.Status);
        _events.Verify(r => r.UpdateAsync(It.IsAny<Event>(), It.IsAny<CancellationToken>()), Times.Never);
        _events.Verify(r => r.StartIfNoneRunningAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
