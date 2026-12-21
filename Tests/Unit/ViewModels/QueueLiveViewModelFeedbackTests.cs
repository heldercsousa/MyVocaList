namespace MyVocaList.Tests.Unit.ViewModels;

public class QueueLiveViewModelFeedbackTests
{
    private readonly FakeTimeProvider _time = new();

    private QueueLiveViewModel CreateSut()
    {
        var queue = new Mock<IQueueService>();
        return new(queue.Object, Mock.Of<IEventService>(), new FakeScreenAwake(), _time, Mock.Of<ILogger<QueueLiveViewModel>>(),
            new AddSingerSheetViewModel(Mock.Of<IPersonService>(), queue.Object),
            new SongPickerSheetViewModel(queue.Object, Mock.Of<ISongRepository>()), Mock.Of<IQueueUndoService>(), Mock.Of<MyVocaList.UI.Services.INavigationService>());
    }

    [Fact]
    // [AC] REQ-QUEUE-47: transient feedback clears by itself after 4 seconds.
    public void ShowFeedback_SchedulesClearAfterFourSeconds_AndClears()
    {
        var sut = CreateSut();

        sut.ShowFeedback("Already in the queue");

        var timer = Assert.Single(_time.Timers);
        Assert.Equal(TimeSpan.FromSeconds(4), timer.DueTime);
        Assert.Equal("Already in the queue", sut.FeedbackText);
        timer.Fire();
        Assert.Equal(string.Empty, sut.FeedbackText);
        Assert.False(sut.HasFeedback);
    }

    [Fact]
    // [AC] REQ-QUEUE-47: a newer message restarts the clear so the old timer never wipes it.
    public void ShowFeedback_NewerMessage_OldTimerDoesNotWipeIt()
    {
        var sut = CreateSut();

        sut.ShowFeedback("first");
        sut.ShowFeedback("second");
        _time.Timers[0].Fire();
        Assert.Equal("second", sut.FeedbackText);

        _time.Timers[^1].Fire();
        Assert.Equal(string.Empty, sut.FeedbackText);
    }

    private sealed class FakeScreenAwake : IScreenAwakeService
    {
        public void SetKeepScreenOn(bool on) { }
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        public List<FakeTimer> Timers { get; } = [];

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var t = new FakeTimer(callback, state, dueTime);
            Timers.Add(t);
            return t;
        }
    }

    private sealed class FakeTimer(TimerCallback callback, object? state, TimeSpan dueTime) : ITimer
    {
        public TimeSpan DueTime { get; private set; } = dueTime;
        public void Fire() => callback(state);
        public bool Change(TimeSpan dueTime, TimeSpan period) { DueTime = dueTime; return true; }
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    [Fact]
    // [AC] REQ-QUEUE-27a: an already-queued rejection from the sheet shows in the live screen feedback line.
    public async Task AddSingerAlreadyInQueue_ShowsMessageInLiveFeedback()
    {
        var queue = new Mock<IQueueService>();
        queue.Setup(q => q.AddSingerAsync(It.IsAny<int>(), 3, It.IsAny<CancellationToken>()))
             .ReturnsAsync((false, "Already in the queue", (MyVocaList.Domain.Entities.QueueEntry?)null));
        var sheet = new AddSingerSheetViewModel(Mock.Of<IPersonService>(), queue.Object);
        var sut = new QueueLiveViewModel(queue.Object, Mock.Of<IEventService>(), new FakeScreenAwake(), _time, Mock.Of<ILogger<QueueLiveViewModel>>(),
            sheet, new SongPickerSheetViewModel(queue.Object, Mock.Of<ISongRepository>()), Mock.Of<IQueueUndoService>(), Mock.Of<MyVocaList.UI.Services.INavigationService>());
        sheet.Open(1);

        await sheet.SelectCommand.ExecuteAsync(new MyVocaList.Contracts.Models.AutocompleteSuggestion("Ana", "", new MyVocaList.Domain.Entity.Person { Id = 3 }));

        Assert.False(sheet.IsOpen);
        Assert.Equal("Already in the queue", sut.FeedbackText);
    }
}
