using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.ReadModels;

namespace MyVocaList.Tests.Unit.ViewModels;

public class QueueLiveViewModelTests
{
    private const int EventId = 7;
    private static readonly DateTime FixedNow = new(2026, 12, 20, 21, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IQueueService> _queue = new();
    private readonly Mock<IEventService> _events = new();
    private readonly FakeScreenAwake _awake = new();
    private readonly FakeTimeProvider _time = new(FixedNow);
    private readonly Mock<ILogger<QueueLiveViewModel>> _logger = new();

    private QueueLiveViewModel CreateSut() => new(_queue.Object, _events.Object, _awake, _time, _logger.Object, new AddSingerSheetViewModel(Mock.Of<IPersonService>(), _queue.Object), new SongPickerSheetViewModel(_queue.Object, Mock.Of<ISongRepository>()), Mock.Of<IQueueUndoService>(), Mock.Of<MyVocaList.UI.Services.INavigationService>());

    private static QueueEntryView Entry(int id) =>
        new(id, id, $"Singer {id}", 1, id, false, null, null, null, null, null);

    private static QueueSnapshot Snap(
        EventStatus status = EventStatus.Started, int round = 1, int waiting = 0, int done = 0, int absent = 0,
        TimeSpan? elapsed = null, DateTime? estimate = null)
    {
        var w = Enumerable.Range(1, waiting).Select(Entry).ToList();
        var d = Enumerable.Range(100, done).Select(Entry).ToList();
        var a = Enumerable.Range(200, absent).Select(Entry).ToList();
        return new QueueSnapshot(EventId, status, round, null, w, d, a, waiting, done, absent,
            elapsed ?? TimeSpan.Zero, estimate, false);
    }

    private void SetupSnapshot(QueueSnapshot snapshot) =>
        _queue.Setup(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(snapshot);

    private void SetupLifecycleOk()
    {
        _events.Setup(e => e.PauseAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync((true, "ok", (Event?)null));
        _events.Setup(e => e.ResumeAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync((true, "ok", (Event?)null));
    }

    [Fact]
    // [AC] REQ-QUEUE-11: header shows status chip, elapsed, estimate, round and counts.
    public async Task Header_BindsSnapshotFields()
    {
        var estimate = new DateTime(2026, 12, 20, 23, 30, 0, DateTimeKind.Utc);
        SetupSnapshot(Snap(EventStatus.Started, round: 3, waiting: 5, done: 2, absent: 1,
            elapsed: TimeSpan.FromSeconds(3725), estimate: estimate));
        var sut = CreateSut();

        await sut.LoadAsync(EventId);

        Assert.Equal("LIVE", sut.StatusText);
        Assert.Equal("1:02:05", sut.ElapsedText);
        Assert.Equal(3, sut.Round);
        Assert.Equal(5, sut.WaitingCount);
        Assert.Equal(2, sut.DoneCount);
        Assert.Equal(1, sut.AbsentCount);
        Assert.Equal(estimate.ToLocalTime().ToString("t"), sut.EstimatedCompletionText);
    }

    [Fact]
    // [AC] REQ-QUEUE-16: counts, round and estimate update after any action, one snapshot per action.
    public async Task Refresh_After_AnyAction_UpdatesCountsRoundEstimate()
    {
        SetupLifecycleOk();
        SetupSnapshot(Snap(EventStatus.Started, round: 1, waiting: 2));
        var sut = CreateSut();
        await sut.LoadAsync(EventId);
        _queue.Invocations.Clear();
        SetupSnapshot(Snap(EventStatus.Paused, round: 2, waiting: 4, done: 1));

        await sut.PauseCommand.ExecuteAsync(null);

        _queue.Verify(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(2, sut.Round);
        Assert.Equal(4, sut.WaitingCount);
        Assert.Equal(1, sut.DoneCount);
    }

    [Theory]
    [InlineData(EventStatus.Created, false, false, false)]
    [InlineData(EventStatus.Started, true, false, true)]
    [InlineData(EventStatus.Paused, false, true, true)]
    [InlineData(EventStatus.Finished, false, false, false)]
    // [AC] REQ-QUEUE-17b: Pause while Started, Resume while Paused, End while Started or Paused.
    public async Task Menu_Pause_WhileStarted_Resume_WhilePaused_End_WhileStartedOrPaused(
        EventStatus status, bool pause, bool resume, bool end)
    {
        SetupSnapshot(Snap(status));
        var sut = CreateSut();

        await sut.LoadAsync(EventId);

        Assert.Equal(pause, sut.IsPauseVisible);
        Assert.Equal(resume, sut.IsResumeVisible);
        Assert.Equal(end, sut.IsEndEventVisible);
    }

    [Fact]
    // [AC] REQ-QUEUE-43: screen on only while Started, off otherwise and when leaving.
    public async Task KeepScreenOn_TrueWhileStarted_FalseOtherwiseAndOnLeave()
    {
        SetupSnapshot(Snap(EventStatus.Started));
        var sut = CreateSut();
        await sut.LoadAsync(EventId);
        Assert.True(_awake.Current);

        SetupSnapshot(Snap(EventStatus.Paused));
        await sut.RefreshAsync();
        Assert.False(_awake.Current);

        SetupSnapshot(Snap(EventStatus.Started));
        await sut.RefreshAsync();
        Assert.True(_awake.Current);

        sut.OnLeave();
        Assert.False(_awake.Current);
    }

    [Fact]
    // [AC] REQ-QUEUE-45: estimate recomputed every 60 s while Started.
    public async Task EstimateTimer_Ticks60s_WhileStarted_Recomputes()
    {
        SetupSnapshot(Snap(EventStatus.Started));
        var sut = CreateSut();
        await sut.LoadAsync(EventId);
        var timer = Assert.Single(_time.Timers, t => t.Period == TimeSpan.FromSeconds(60));
        Assert.Equal(TimeSpan.FromSeconds(60), timer.Period);
        _queue.Invocations.Clear();

        timer.Fire();
        await sut.PendingTick;

        _queue.Verify(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    // [AC] REQ-QUEUE-47: transient message shown in the feedback line.
    public void FeedbackLine_ShowsTransientMessage()
    {
        var sut = CreateSut();

        sut.ShowFeedback("Already in the queue");

        Assert.Equal("Already in the queue", sut.FeedbackText);
        Assert.True(sut.HasFeedback);
    }

    [Fact]
    // [AC] REQ-QUEUE-13: first 3 waiting highlighted; later ones form the Later part of the single Waiting list.
    public async Task UpNext_First3Highlighted_LaterFollowsInOneList()
    {
        SetupSnapshot(Snap(waiting: 5));
        var sut = CreateSut();

        await sut.LoadAsync(EventId);

        Assert.Equal(3, sut.UpNext.Count);
        Assert.Equal(2, sut.Later.Count);
        Assert.Equal(5, sut.Waiting.Count);
        Assert.True(sut.IsFirstLaterRow(sut.Later[0]));
    }

    [Fact]
    // [AC] REQ-QUEUE-14: Done and Absent sections collapsed with count in the title.
    public async Task DoneAndAbsentSections_CollapsedWithCountTitles()
    {
        SetupSnapshot(Snap(done: 4, absent: 2));
        var sut = CreateSut();

        await sut.LoadAsync(EventId);

        Assert.False(sut.IsDoneExpanded);
        Assert.False(sut.IsAbsentExpanded);
        Assert.Equal("Done (4)", sut.DoneTitle);
        Assert.Equal("Absent (2)", sut.AbsentTitle);
    }

    private sealed class FakeScreenAwake : IScreenAwakeService
    {
        public bool Current { get; private set; }
        public void SetKeepScreenOn(bool on) => Current = on;
    }

    private sealed class FakeTimeProvider(DateTime utcNow) : TimeProvider
    {
        public List<FakeTimer> Timers { get; } = [];
        public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);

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
        public void Fire() => callback(state);
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
