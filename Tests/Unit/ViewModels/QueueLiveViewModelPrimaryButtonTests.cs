using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.ReadModels;

namespace MyVocaList.Tests.Unit.ViewModels;

public class QueueLiveViewModelPrimaryButtonTests
{
    private const int EventId = 7;
    private static readonly DateTime FixedNow = new(2026, 12, 20, 21, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IQueueService> _queue = new();
    private readonly Mock<IEventService> _events = new();
    private readonly Mock<IScreenAwakeService> _awake = new();
    private readonly Mock<ILogger<QueueLiveViewModel>> _logger = new();
    private readonly FixedTime _time = new(FixedNow);

    private static QueueEntryView Entry(int id) => new(id, 1, "P" + id, 1, 0, false, null, null, null, null, null);

    private async Task<QueueLiveViewModel> OpenedAsync(EventStatus status, bool singing, int waiting, int done, int absent)
    {
        var now = singing ? Entry(1) : null;
        var wait = Enumerable.Range(10, waiting).Select(Entry).ToList();
        _queue.Setup(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueueSnapshot(EventId, status, 1, now, wait, [], [], waiting, done, absent, TimeSpan.Zero, null, false));
        var sut = new QueueLiveViewModel(_queue.Object, _events.Object, _awake.Object, _time, _logger.Object,
            new AddSingerSheetViewModel(Mock.Of<IPersonService>(), _queue.Object),
            new SongPickerSheetViewModel(_queue.Object, Mock.Of<MyVocaList.Domain.RepositoryInterface.ISongRepository>()), Mock.Of<IQueueUndoService>(), Mock.Of<MyVocaList.UI.Services.INavigationService>());
        await sut.LoadAsync(EventId);
        return sut;
    }

    [Theory]
    // [AC] REQ-QUEUE-41: the primary button label and enabled state follow the queue state.
    [InlineData(EventStatus.Created, false, 0, 0, 0, "Start event", true, "play_arrow_filled")]
    [InlineData(EventStatus.Started, true, 2, 0, 0, "Finish", true, "check_filled")]
    [InlineData(EventStatus.Started, false, 2, 0, 0, "Start singer", true, "mic_filled")]
    [InlineData(EventStatus.Started, false, 2, 1, 0, "Next singer", true, "mic_filled")]
    [InlineData(EventStatus.Started, false, 0, 0, 0, "Start singer", false, "mic_filled")]
    [InlineData(EventStatus.Paused, false, 2, 0, 0, "Resume", true, "play_arrow_filled")]
    [InlineData(EventStatus.Paused, true, 2, 0, 0, "Resume", true, "play_arrow_filled")]
    [InlineData(EventStatus.Finished, false, 0, 1, 0, "Next singer", false, "mic_filled")]
    public async Task PrimaryButton_StateDriven(EventStatus status, bool singing, int waiting, int done, int absent, string label, bool enabled, string icon)
    {
        var sut = await OpenedAsync(status, singing, waiting, done, absent);

        Assert.Equal(label, sut.PrimaryText);
        Assert.Equal(enabled, sut.IsPrimaryEnabled);
        Assert.Equal(icon, sut.PrimaryIcon);
    }

    [Fact]
    // [AC] REQ-QUEUE-41: not-Ready next singer opens the Ready-check instead of promoting.
    public async Task StartSingerOrNextSinger_NextNotReady_OpensReadyCheckInsteadOfPromoting()
    {
        var sut = await OpenedAsync(EventStatus.Started, false, 2, 0, 0);
        _queue.Setup(q => q.PromoteNextAsync(EventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "", new PromotionResult(PromotionOutcome.NeedsReadyDecision, null, 10, null)));

        await sut.PrimaryCommand.ExecuteAsync(null);

        Assert.True(sut.IsReadyCheckSheetOpen);
        Assert.Equal(10, sut.ReadyCheckCandidateEntryId);
        Assert.False(sut.ReadyCheckAfterFinish);
    }

    [Fact]
    // [AC] REQ-QUEUE-06: Start event starts the event and does not promote anyone.
    public async Task StartEvent_CallsStartAsync_NotPromote()
    {
        var sut = await OpenedAsync(EventStatus.Created, false, 0, 0, 0);
        _events.Setup(e => e.StartAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync((true, "", (MyVocaList.Domain.Entities.Event?)null));

        await sut.PrimaryCommand.ExecuteAsync(null);

        _events.Verify(e => e.StartAsync(EventId, It.IsAny<CancellationToken>()), Times.Once);
        _queue.Verify(q => q.PromoteNextAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-QUEUE-06a: a refused start shows the service message in the feedback line.
    public async Task StartEvent_OtherRunning_ShowsMessage()
    {
        var sut = await OpenedAsync(EventStatus.Created, false, 0, 0, 0);
        _events.Setup(e => e.StartAsync(EventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, "Another event is running. End it first.", (MyVocaList.Domain.Entities.Event?)null));

        await sut.PrimaryCommand.ExecuteAsync(null);

        Assert.Equal("Another event is running. End it first.", sut.FeedbackText);
    }

    [Fact]
    // [AC] REQ-QUEUE-41: while Paused the main button resumes the event and does not finish the singer.
    public async Task PrimaryButton_PausedWhileSinging_ResumesAndDoesNotFinish()
    {
        var sut = await OpenedAsync(EventStatus.Paused, true, 2, 0, 0);
        _events.Setup(e => e.ResumeAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync((true, "", (MyVocaList.Domain.Entities.Event?)null));

        await sut.PrimaryCommand.ExecuteAsync(null);

        _events.Verify(e => e.ResumeAsync(EventId, It.IsAny<CancellationToken>()), Times.Once);
        _queue.Verify(q => q.FinishSingerAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private sealed class FixedTime(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) => new NoopTimer();
    }

    private sealed class NoopTimer : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
