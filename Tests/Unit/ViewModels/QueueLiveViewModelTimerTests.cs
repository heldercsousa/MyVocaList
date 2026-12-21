using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.ReadModels;

namespace MyVocaList.Tests.Unit.ViewModels;

public class QueueLiveViewModelTimerTests
{
    private const int EventId = 7;
    private static readonly DateTime T0 = new(2026, 12, 20, 21, 0, 0, DateTimeKind.Utc);

    private sealed class ClockTime(DateTime start) : TimeProvider
    {
        public DateTime Now { get; set; } = start;
        public List<FakeTimer> Timers { get; } = [];
        public override DateTimeOffset GetUtcNow() => new(Now, TimeSpan.Zero);
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var t = new FakeTimer(callback, state, period);
            Timers.Add(t);
            return t;
        }
    }

    private sealed class FakeTimer(TimerCallback callback, object? state, TimeSpan period) : ITimer
    {
        public TimeSpan Period { get; } = period;
        public bool Disposed { get; private set; }
        public void Fire() => callback(state);
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;
        public void Dispose() => Disposed = true;
        public ValueTask DisposeAsync() { Disposed = true; return ValueTask.CompletedTask; }
    }

    private async Task<(QueueLiveViewModel Sut, ClockTime Time)> LoadedAsync(
        EventStatus status, int pausedSeconds, DateTime? eventPausedAt, DateTime now)
    {
        var events = new Mock<IEventService>();
        events.Setup(e => e.GetAsync(EventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "ok", new Event { Name = "N", Venue = null!, Mode = QueueMode.Bandoke, Status = status, PausedAt = eventPausedAt }));
        var queue = new Mock<IQueueService>();
        var entry = new QueueEntryView(42, 1, "Ana", 1, 0, true, null, null, null, T0, null, pausedSeconds);
        queue.Setup(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueueSnapshot(EventId, status, 1, entry, [], [], [], 0, 0, 0, TimeSpan.Zero, null, false));
        var time = new ClockTime(now);
        var sut = new QueueLiveViewModel(queue.Object, events.Object, Mock.Of<IScreenAwakeService>(), time,
            Mock.Of<ILogger<QueueLiveViewModel>>(),
            new AddSingerSheetViewModel(Mock.Of<IPersonService>(), queue.Object),
            new SongPickerSheetViewModel(queue.Object, Mock.Of<MyVocaList.Domain.RepositoryInterface.ISongRepository>()),
            Mock.Of<IQueueUndoService>(), Mock.Of<MyVocaList.UI.Services.INavigationService>());
        await sut.LoadAsync(EventId);
        return (sut, time);
    }

    [Fact]
    // [AC] REQ-QUEUE-08: paused time is excluded from the Now Singing timer
    public async Task Started_ExcludesPausedSeconds()
    {
        var (sut, _) = await LoadedAsync(EventStatus.Started, 30, null, T0.AddSeconds(95));
        Assert.Equal("1:05", sut.TimerText);
    }

    [Fact]
    // [AC] REQ-QUEUE-12: the Now Singing timer ticks every second while Started
    public async Task Started_OneSecondTick_UpdatesTimer()
    {
        var (sut, time) = await LoadedAsync(EventStatus.Started, 0, null, T0.AddSeconds(65));
        var tick = Assert.Single(time.Timers, t => t.Period == TimeSpan.FromSeconds(1));
        time.Now = T0.AddSeconds(66);
        tick.Fire();
        Assert.Equal("1:06", sut.TimerText);
    }

    [Fact]
    // [AC] REQ-QUEUE-07: the Now Singing timer is frozen while Paused
    public async Task Paused_FrozenAtPausedAt_NoOneSecondTick()
    {
        var (sut, time) = await LoadedAsync(EventStatus.Paused, 10, T0.AddSeconds(70), T0.AddSeconds(500));
        Assert.Equal("1:00", sut.TimerText);
        Assert.DoesNotContain(time.Timers, t => t.Period == TimeSpan.FromSeconds(1));
    }

    [Fact]
    // [AC] REQ-QUEUE-12: the one-second tick stops when the page is left
    public async Task OnLeave_StopsOneSecondTick()
    {
        var (sut, time) = await LoadedAsync(EventStatus.Started, 0, null, T0.AddSeconds(5));
        sut.OnLeave();
        Assert.True(Assert.Single(time.Timers, t => t.Period == TimeSpan.FromSeconds(1)).Disposed);
    }

    [Fact]
    // [AC] REQ-QUEUE-11: the header Elapsed time advances on the one-second tick while Started
    public async Task Started_OneSecondTick_AdvancesElapsedText()
    {
        var (sut, time) = await LoadedAsync(EventStatus.Started, 0, null, T0.AddSeconds(5));
        Assert.Equal("0:00", sut.ElapsedText);
        var tick = Assert.Single(time.Timers, t => t.Period == TimeSpan.FromSeconds(1));
        time.Now = T0.AddSeconds(71);
        tick.Fire();
        Assert.Equal("1:06", sut.ElapsedText);
    }

    [Fact]
    // [AC] REQ-QUEUE-11: the header Elapsed time is frozen while Paused
    public async Task Paused_ElapsedText_NotTicking()
    {
        var (sut, time) = await LoadedAsync(EventStatus.Paused, 10, T0.AddSeconds(70), T0.AddSeconds(500));
        Assert.Equal("0:00", sut.ElapsedText);
        Assert.DoesNotContain(time.Timers, t => t.Period == TimeSpan.FromSeconds(1));
    }
}
