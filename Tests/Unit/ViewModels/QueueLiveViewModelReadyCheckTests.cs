using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.ReadModels;

namespace MyVocaList.Tests.Unit.ViewModels;

public class QueueLiveViewModelReadyCheckTests
{
    private const int EventId = 7;
    private const int SingingId = 42;
    private const int CandidateId = 9;
    private static readonly DateTime FixedNow = new(2026, 12, 20, 21, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IQueueService> _queue = new();
    private readonly Mock<IEventService> _events = new();
    private readonly Mock<IScreenAwakeService> _awake = new();
    private readonly Mock<ILogger<QueueLiveViewModel>> _logger = new();
    private readonly FixedTime _time = new(FixedNow);

    private static PromotionResult Needs(int id = CandidateId) => new(PromotionOutcome.NeedsReadyDecision, null, id, null);

    private async Task<QueueLiveViewModel> OpenedAsync(bool afterFinish)
    {
        var singing = new QueueEntryView(SingingId, 1, "Ana", 1, 0, true, null, null, null, FixedNow.AddSeconds(-5), null);
        _queue.Setup(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueueSnapshot(EventId, EventStatus.Started, 1, singing, [], [], [], 0, 0, 0,
                TimeSpan.Zero, null, false));
        _queue.Setup(q => q.FinishSingerAsync(SingingId, It.IsAny<CancellationToken>())).ReturnsAsync((true, "", Needs()));
        _queue.Setup(q => q.MarkAbsentAsync(SingingId, It.IsAny<CancellationToken>())).ReturnsAsync((true, "", Needs()));
        var sut = new QueueLiveViewModel(_queue.Object, _events.Object, _awake.Object, _time, _logger.Object, new AddSingerSheetViewModel(Mock.Of<IPersonService>(), _queue.Object), new SongPickerSheetViewModel(_queue.Object, Mock.Of<MyVocaList.Domain.RepositoryInterface.ISongRepository>()), Mock.Of<IQueueUndoService>(), Mock.Of<MyVocaList.UI.Services.INavigationService>());
        await sut.LoadAsync(EventId);
        await (afterFinish ? sut.FinishCommand : sut.AbsentCommand).ExecuteAsync(null);
        return sut;
    }

    private void SetupMove(bool extends, PromotionResult result) =>
        _queue.Setup(q => q.MoveToEndOfNext3Async(CandidateId, extends, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "", result));

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    // [AC] REQ-QUEUE-30: a not-Ready next singer opens the Ready-check sheet for the candidate; REQ-QUEUE-38a: the move extends the Finish undo unit only when opened by Finish.
    public async Task MoveToEnd_FromFinishOrAbsent_SetsExtendsPrevious(bool afterFinish, bool extends)
    {
        var sut = await OpenedAsync(afterFinish);

        Assert.True(sut.IsReadyCheckSheetOpen);
        Assert.Equal(CandidateId, sut.ReadyCheckCandidateEntryId);
        Assert.Equal(afterFinish, sut.ReadyCheckAfterFinish);
        _queue.Verify(q => q.FinishSingerAsync(SingingId, It.IsAny<CancellationToken>()), afterFinish ? Times.Once : Times.Never);
        _queue.Verify(q => q.MarkAbsentAsync(SingingId, It.IsAny<CancellationToken>()), afterFinish ? Times.Never : Times.Once);

        SetupMove(extends, new PromotionResult(PromotionOutcome.Promoted, 5, null, null));
        await sut.MoveToEndCommand.ExecuteAsync(null);

        _queue.Verify(q => q.MoveToEndOfNext3Async(CandidateId, extends, It.IsAny<CancellationToken>()), Times.Once);
        Assert.False(sut.IsReadyCheckSheetOpen);
    }

    [Fact]
    // [AC] REQ-QUEUE-30: another not-Ready singer reopens the sheet and keeps the after-Finish flag.
    public async Task MoveToEndChosen_ReopensIfNeedsReadyAgain_KeepsAfterFinishFlag()
    {
        var sut = await OpenedAsync(afterFinish: true);
        SetupMove(true, Needs(11));

        await sut.MoveToEndCommand.ExecuteAsync(null);

        Assert.True(sut.IsReadyCheckSheetOpen);
        Assert.Equal(11, sut.ReadyCheckCandidateEntryId);
        Assert.True(sut.ReadyCheckAfterFinish);
    }

    [Fact]
    // [AC] REQ-QUEUE-30b: nothing to move closes the sheet and tells the admin what to do; one service call.
    public async Task NothingToMove_ClosesSheet_ShowsTickReadyOrAddAnotherSinger()
    {
        var sut = await OpenedAsync(afterFinish: true);
        SetupMove(true, new PromotionResult(PromotionOutcome.NothingToMove, null, null, null));

        await sut.MoveToEndCommand.ExecuteAsync(null);

        Assert.False(sut.IsReadyCheckSheetOpen);
        Assert.Equal("Tick Ready or add another singer", sut.FeedbackText);
        _queue.Verify(q => q.MoveToEndOfNext3Async(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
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

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    // [AC] REQ-QUEUE-17c: returning from the performance view with a candidate opens the Ready-check sheet with the same Finish flag.
    public async Task ReturnedWithCandidate_OpensReadyCheckSheetWithSameFlag(bool afterFinish)
    {
        _queue.Setup(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueueSnapshot(EventId, EventStatus.Started, 1, null, [], [], [], 0, 0, 0, TimeSpan.Zero, null, false));
        var sut = new QueueLiveViewModel(_queue.Object, _events.Object, _awake.Object, _time, _logger.Object, new AddSingerSheetViewModel(Mock.Of<IPersonService>(), _queue.Object), new SongPickerSheetViewModel(_queue.Object, Mock.Of<MyVocaList.Domain.RepositoryInterface.ISongRepository>()), Mock.Of<IQueueUndoService>(), Mock.Of<MyVocaList.UI.Services.INavigationService>())
        {
            ReadyCandidateRaw = CandidateId.ToString(),
            ReadyAfterFinishRaw = afterFinish.ToString()
        };

        await sut.LoadAsync(EventId);

        Assert.True(sut.IsReadyCheckSheetOpen);
        Assert.Equal(CandidateId, sut.ReadyCheckCandidateEntryId);
        Assert.Equal(afterFinish, sut.ReadyCheckAfterFinish);

        SetupMove(afterFinish, new PromotionResult(PromotionOutcome.Promoted, 5, null, null));
        await sut.MoveToEndCommand.ExecuteAsync(null);
        _queue.Verify(q => q.MoveToEndOfNext3Async(CandidateId, afterFinish, It.IsAny<CancellationToken>()), Times.Once);
    }
}
