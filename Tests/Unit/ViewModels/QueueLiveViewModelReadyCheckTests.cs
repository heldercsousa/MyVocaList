using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.ReadModels;

namespace MyVocaList.Tests.Unit.ViewModels;

public class QueueLiveViewModelReadyCheckTests
{
    private const int EventId = 7;
    private const int SingingId = 42;
    private const int CandidateId = 9;
    private const int NextCandidateId = 11;
    private static readonly DateTime FixedNow = new(2026, 12, 20, 21, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IQueueService> _queue = new();
    private readonly Mock<IEventService> _events = new();
    private readonly Mock<IScreenAwakeService> _awake = new();
    private readonly Mock<ILogger<QueueLiveViewModel>> _logger = new();
    private readonly FixedTime _time = new(FixedNow);
    private QueueEntryView? _singing;
    private IReadOnlyList<QueueEntryView> _waiting = [];

    private static PromotionResult Needs(int id = CandidateId) => new(PromotionOutcome.NeedsReadyDecision, null, id, null);

    private static QueueEntryView Entry(int id, string name) =>
        new(id, id, name, 1, 0, false, null, null, null, null, null);

    private static PromotionResult Promoted() => new(PromotionOutcome.Promoted, CandidateId, null, null);

    private static IReadOnlyList<QueueEntryView> Queue(int count) =>
        new[] { Entry(CandidateId, "Bruno"), Entry(NextCandidateId, "Carla"), Entry(12, "Duda"), Entry(13, "Edu") }
            .Take(count).ToList();

    private QueueLiveViewModel Create()
    {
        _queue.Setup(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new QueueSnapshot(EventId, EventStatus.Started, 1, _singing, _waiting, [], [],
                _waiting.Count, 0, 0, TimeSpan.Zero, null, false));
        return new QueueLiveViewModel(_queue.Object, _events.Object, _awake.Object, _time,
            _logger.Object, new AddSingerSheetViewModel(Mock.Of<IPersonService>(), _queue.Object),
            new SongPickerSheetViewModel(_queue.Object, Mock.Of<MyVocaList.Domain.RepositoryInterface.ISongRepository>()),
            Mock.Of<IQueueUndoService>(), Mock.Of<MyVocaList.UI.Services.INavigationService>());
    }

    /// <summary>Opens the sheet through the given action; the queue becomes <paramref name="after"/> only once it ran.</summary>
    private async Task<QueueLiveViewModel> OpenedAsync(string origin, IReadOnlyList<QueueEntryView> after)
    {
        var fromMain = origin == "Main";
        _singing = fromMain ? null : new QueueEntryView(SingingId, 0, "Ana", 1, 0, true, null, null, null, FixedNow, null);
        _waiting = fromMain ? after : [];

        void Act()
        {
            _singing = null;
            _waiting = after;
        }

        _queue.Setup(q => q.FinishSingerAsync(SingingId, It.IsAny<CancellationToken>())).Callback(Act).ReturnsAsync((true, "", Needs()));
        _queue.Setup(q => q.MarkAbsentAsync(SingingId, It.IsAny<CancellationToken>())).Callback(Act).ReturnsAsync((true, "", Needs()));
        _queue.Setup(q => q.PromoteNextAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync((true, "", Needs()));

        var sut = Create();
        await sut.LoadAsync(EventId);
        var command = origin switch { "Main" => sut.PrimaryCommand, "Finish" => sut.FinishCommand, _ => sut.AbsentCommand };
        await command.ExecuteAsync(null);
        return sut;
    }

    private void SetupStart(bool success = true, string message = "", PromotionResult? result = null) =>
        _queue.Setup(q => q.StartNotReadyAsync(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((success, message, result));

    private void SetupMove(bool extends, PromotionResult result) =>
        _queue.Setup(q => q.MoveToEndOfNext3Async(CandidateId, extends, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "", result));

    [Theory]
    [InlineData(4, "Move to 3rd", true)]
    [InlineData(2, "Move to end", true)]
    [InlineData(1, "Move to 3rd", false)]
    // [AC] REQ-QUEUE-30: the sheet names the singer; the move label and visibility follow the Waiting count.
    public async Task Opened_LabelsFollowWaitingCount(int count, string moveText, bool moveVisible)
    {
        var sut = await OpenedAsync("Main", Queue(count));

        Assert.True(sut.IsReadyCheckSheetOpen);
        Assert.Equal("Start Bruno now", sut.ReadyCheckStartText);
        Assert.Equal(moveVisible, sut.IsReadyCheckMoveVisible);
        if (moveVisible) Assert.Equal(moveText, sut.ReadyCheckMoveText);
    }

    [Fact]
    // [AC] REQ-QUEUE-30: the name and count are read after the refresh, also for a sole singer who just finished.
    public async Task Opened_SoleSingerJustFinished_IsNamedWithoutMove()
    {
        var sut = await OpenedAsync("Finish", [Entry(CandidateId, "Ana")]);

        Assert.Equal("Start Ana now", sut.ReadyCheckStartText);
        Assert.False(sut.IsReadyCheckMoveVisible);
    }

    [Fact]
    // [AC] REQ-QUEUE-30: the button never shows an empty name.
    public async Task Opened_CandidateNotInSnapshot_UsesNeutralText()
    {
        var sut = await OpenedAsync("Finish", []);

        Assert.Equal("Start next singer now", sut.ReadyCheckStartText);
    }

    [Theory]
    [InlineData("Main", false, false)]
    [InlineData("Finish", true, true)]
    [InlineData("Absent", false, true)]
    // [AC] REQ-QUEUE-30, REQ-QUEUE-38a, REQ-QUEUE-38b: the origin decides what joins the undo unit and survives the next candidate.
    public async Task MoveThenStart_ExtendsUndoUnitByOrigin(string origin, bool moveExtends, bool startExtends)
    {
        var sut = await OpenedAsync(origin, Queue(3));
        _queue.Setup(q => q.MoveToEndOfNext3Async(CandidateId, moveExtends, It.IsAny<CancellationToken>()))
            .Callback(() => _waiting = [Entry(NextCandidateId, "Carla"), Entry(CandidateId, "Bruno")])
            .ReturnsAsync((true, "", Needs(NextCandidateId)));
        SetupStart(result: Promoted());

        await sut.MoveToEndCommand.ExecuteAsync(null);

        Assert.True(sut.IsReadyCheckSheetOpen);
        Assert.Equal("Start Carla now", sut.ReadyCheckStartText);
        Assert.Equal("Move to end", sut.ReadyCheckMoveText);

        await sut.StartNowCommand.ExecuteAsync(null);

        _queue.Verify(q => q.StartNotReadyAsync(NextCandidateId, startExtends, It.IsAny<CancellationToken>()), Times.Once);
        Assert.False(sut.IsReadyCheckSheetOpen);
        Assert.False(sut.HasFeedback);
    }

    [Theory]
    [InlineData(false, "Someone is already singing")]
    [InlineData(true, "Resume the event first")]
    // [AC] REQ-QUEUE-30c: a refused or Blocked Start shows its message in the feedback line.
    public async Task StartNow_Message_GoesToFeedback(bool success, string message)
    {
        var sut = await OpenedAsync("Main", Queue(2));
        SetupStart(success, message, success ? new PromotionResult(PromotionOutcome.Blocked, null, null, message) : null);

        await sut.StartNowCommand.ExecuteAsync(null);

        Assert.False(sut.IsReadyCheckSheetOpen);
        Assert.Equal(message, sut.FeedbackText);
    }

    [Fact]
    // [AC] REQ-QUEUE-30c: a second tap while Start is running is ignored.
    public async Task StartNow_Running_CannotExecuteAgain()
    {
        var sut = await OpenedAsync("Main", Queue(2));
        var pending = new TaskCompletionSource<(bool, string, PromotionResult?)>();
        _queue.Setup(q => q.StartNotReadyAsync(CandidateId, false, It.IsAny<CancellationToken>())).Returns(pending.Task);

        var running = sut.StartNowCommand.ExecuteAsync(null);

        Assert.False(sut.StartNowCommand.CanExecute(null));
        pending.SetResult((true, "", Promoted()));
        await running;
    }

    [Theory]
    [InlineData("Cancel")]
    [InlineData("Back")]
    [InlineData("TapOutside")]
    // [AC] REQ-QUEUE-30a: every dismissal closes the sheet and changes nothing.
    public async Task Dismiss_Cancel_Back_TapOutside_CallsNoService(string dismissal)
    {
        var sut = await OpenedAsync("Finish", Queue(2));
        _queue.Invocations.Clear();

        sut.DismissReadyCheckCommand.Execute(dismissal);

        Assert.False(sut.IsReadyCheckSheetOpen);
        _queue.VerifyNoOtherCalls();
    }

    [Fact]
    // [AC] REQ-QUEUE-30b: nothing to move closes the sheet and tells the admin what to do; one service call.
    public async Task NothingToMove_ClosesSheet_ShowsTickReadyOrAddAnotherSinger()
    {
        var sut = await OpenedAsync("Finish", Queue(2));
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
    // [AC] REQ-QUEUE-17c, REQ-QUEUE-38b: back from the performance view the sheet opens with the same flag; Start joins that unit.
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

        SetupStart(result: Promoted());
        await sut.StartNowCommand.ExecuteAsync(null);
        _queue.Verify(q => q.StartNotReadyAsync(CandidateId, true, It.IsAny<CancellationToken>()), Times.Once);

        SetupMove(afterFinish, new PromotionResult(PromotionOutcome.Promoted, 5, null, null));
        await sut.MoveToEndCommand.ExecuteAsync(null);
        _queue.Verify(q => q.MoveToEndOfNext3Async(CandidateId, afterFinish, It.IsAny<CancellationToken>()), Times.Once);
    }
}
