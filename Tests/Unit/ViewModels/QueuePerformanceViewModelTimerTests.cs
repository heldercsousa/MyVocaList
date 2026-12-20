using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.ReadModels;
using MyVocaList.UI.Services;

namespace MyVocaList.Tests.Unit.ViewModels;

public class QueuePerformanceViewModelTimerTests
{
    private const int EventId = 7;
    private const int EntryId = 42;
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

    private async Task<(QueuePerformanceViewModel Sut, ClockTime Time)> LoadedAsync(
        EventStatus status, int pausedSeconds, DateTime? eventPausedAt, DateTime now)
    {
        var events = new Mock<IEventService>();
        events.Setup(e => e.GetAsync(EventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "ok", new Event { Name = "N", Venue = null!, Mode = QueueMode.Bandoke, Status = status, PausedAt = eventPausedAt }));
        var entry = new QueueEntryView(EntryId, 1, "Ana", 1, 0, true, null, null, null, T0, null, pausedSeconds);
        var queue = new Mock<IQueueService>();
        queue.Setup(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueueSnapshot(EventId, status, 1, entry, [], [], [], 0, 0, 0, TimeSpan.Zero, null, false));
        var time = new ClockTime(now);
        var sut = new QueuePerformanceViewModel(queue.Object, events.Object, new Mock<ISongService>().Object,
            new Mock<IQueueEntryRepository>().Object, new Mock<INavigationService>().Object, time)
        { EventIdRaw = EventId.ToString(), EntryIdRaw = EntryId.ToString() };
        await sut.LoadAsync();
        return (sut, time);
    }

    [Fact]
    // [AC] REQ-QUEUE-12: the running performance timer ticks every second while Started
    public async Task Started_TickEverySecond_UpdatesTimer()
    {
        var (sut, time) = await LoadedAsync(EventStatus.Started, 0, null, T0.AddSeconds(65));
        Assert.Equal("1:05", sut.TimerText);
        var timer = Assert.Single(time.Timers);
        Assert.Equal(TimeSpan.FromSeconds(1), timer.Period);
        time.Now = T0.AddSeconds(66);
        timer.Fire();
        Assert.Equal("1:06", sut.TimerText);
    }

    [Fact]
    // [AC] REQ-QUEUE-08: paused time is excluded from the timer
    public async Task Started_ExcludesPausedSeconds()
    {
        var (sut, _) = await LoadedAsync(EventStatus.Started, 30, null, T0.AddSeconds(95));
        Assert.Equal("1:05", sut.TimerText);
    }

    [Fact]
    // [AC] REQ-QUEUE-07: the Now Singing timer is frozen while Paused (no tick timer, value at PausedAt)
    public async Task Paused_TimerFrozenAtPausedAt_NoTick()
    {
        var (sut, time) = await LoadedAsync(EventStatus.Paused, 10, T0.AddSeconds(70), T0.AddSeconds(500));
        Assert.Equal("1:00", sut.TimerText);
        Assert.Empty(time.Timers);
    }

    [Fact]
    // [AC] REQ-QUEUE-12: the tick stops when the page is left
    public async Task OnLeave_StopsTick()
    {
        var (sut, time) = await LoadedAsync(EventStatus.Started, 0, null, T0.AddSeconds(5));
        sut.OnLeave();
        Assert.True(Assert.Single(time.Timers).Disposed);
    }
}
