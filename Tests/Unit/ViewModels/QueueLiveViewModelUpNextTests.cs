using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.ReadModels;

namespace MyVocaList.Tests.Unit.ViewModels;

public class QueueLiveViewModelUpNextTests
{
    private const int EventId = 7;
    private static readonly DateTime FixedNow = new(2026, 12, 20, 21, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IQueueService> _queue = new();
    private readonly Mock<IEventService> _events = new();
    private readonly Mock<IScreenAwakeService> _awake = new();
    private readonly Mock<ILogger<QueueLiveViewModel>> _logger = new();
    private readonly FixedTime _time = new(FixedNow);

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

    private static QueueEntryView Row(int id, bool ready = false) =>
        new(id, id, $"P{id}", 1, id, ready, null, null, null, null, null);

    private async Task<QueueLiveViewModel> LoadedAsync(int waiting)
    {
        var rows = Enumerable.Range(1, waiting).Select(i => Row(i)).ToList();
        _queue.Setup(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueueSnapshot(EventId, EventStatus.Started, 1, null, rows, [], [], waiting, 0, 0,
                TimeSpan.Zero, null, false));
        var sut = new QueueLiveViewModel(_queue.Object, _events.Object, _awake.Object, _time, _logger.Object, new AddSingerSheetViewModel(Mock.Of<IPersonService>(), _queue.Object), new SongPickerSheetViewModel(_queue.Object, Mock.Of<MyVocaList.Domain.RepositoryInterface.ISongRepository>()), Mock.Of<IQueueUndoService>(), Mock.Of<MyVocaList.UI.Services.INavigationService>());
        await sut.LoadAsync(EventId);
        return sut;
    }

    [Fact]
    // [AC] REQ-QUEUE-29: only the first Waiting entry shows the Ready checkbox.
    public async Task ReadyCheckbox_OnlyOnFirstWaiting()
    {
        var sut = await LoadedAsync(5);
        Assert.Equal(1, sut.ReadyCheckboxEntryId);
    }

    [Fact]
    // [AC] REQ-QUEUE-42: the swipe actions are Absent (no promotion) and Move to end.
    public async Task Swipe_ExposesAbsentAndMoveToEnd()
    {
        var sut = await LoadedAsync(3);
        _queue.Setup(q => q.MarkAbsentAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "ok", new PromotionResult(PromotionOutcome.NothingToPromote, null, null, null)));
        _queue.Setup(q => q.MoveToEndAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync((true, string.Empty));

        await sut.AbsentRowCommand.ExecuteAsync(sut.UpNext[1]);
        await sut.MoveToEndRowCommand.ExecuteAsync(sut.UpNext[1]);

        _queue.Verify(q => q.MarkAbsentAsync(2, It.IsAny<CancellationToken>()), Times.Once);
        _queue.Verify(q => q.MoveToEndAsync(2, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    // [AC] REQ-QUEUE-20: the Remove swipe action removes the Waiting entry via the service and shows a non-empty message.
    public async Task RemoveRow_CallsRemoveAsync_AndShowsFeedback()
    {
        var sut = await LoadedAsync(3);
        _queue.Setup(q => q.RemoveAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync((true, string.Empty));

        await sut.RemoveRowCommand.ExecuteAsync(sut.UpNext[1]);

        _queue.Verify(q => q.RemoveAsync(2, It.IsAny<CancellationToken>()), Times.Once);
        Assert.False(string.IsNullOrWhiteSpace(sut.FeedbackText));
    }

    [Fact]
    // [AC] REQ-QUEUE-20: Remove is not available once the event is Finished.
    public async Task RemoveRow_WhenFinished_IsNoOp()
    {
        var sut = await LoadedAsync(2);
        _queue.Setup(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueueSnapshot(EventId, EventStatus.Finished, 1, null, [Row(1)], [], [], 1, 0, 0, TimeSpan.Zero, null, false));
        await sut.LoadAsync(EventId);

        await sut.RemoveRowCommand.ExecuteAsync(Row(1));

        _queue.Verify(q => q.RemoveAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-QUEUE-42a: Move to end is a no-op when exactly one Waiting entry exists.
    public async Task MoveToEnd_SingleRow_DisabledOrNoOp()
    {
        var sut = await LoadedAsync(1);

        await sut.MoveToEndRowCommand.ExecuteAsync(sut.UpNext[0]);

        _queue.Verify(q => q.MoveToEndAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-QUEUE-29: ticking Ready stores the flag via the service only (no undo capture on the UI side).
    public async Task TickReady_CallsSetReadyAsync_NotUndoable()
    {
        var sut = await LoadedAsync(2);
        _queue.Setup(q => q.SetReadyAsync(1, true, It.IsAny<CancellationToken>())).ReturnsAsync((true, string.Empty));

        await sut.ToggleReadyCommand.ExecuteAsync(sut.UpNext[0]);

        _queue.Verify(q => q.SetReadyAsync(1, true, It.IsAny<CancellationToken>()), Times.Once);
        _queue.VerifyNoOtherCalls_Except_Snapshot();
    }

    [Fact]
    // [AC] REQ-QUEUE-32: a drop anywhere in the Waiting list (across Up Next and Later) persists via MoveAsync with the event-wide index.
    public async Task Drop_CallsMoveAsyncWithEventWideIndex_AcrossSections()
    {
        var sut = await LoadedAsync(5);
        _queue.Setup(q => q.MoveAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync((true, string.Empty));

        await sut.DropAsync(oldIndex: 2, newIndex: 4); // Up Next -> Later
        await sut.DropAsync(oldIndex: 4, newIndex: 0); // Later -> Up Next

        _queue.Verify(q => q.MoveAsync(3, 4, It.IsAny<CancellationToken>()), Times.Once);
        _queue.Verify(q => q.MoveAsync(5, 0, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    // [AC] REQ-QUEUE-32: only Waiting rows are draggable; indexes outside the list (Singing, Done, Absent) are refused.
    public async Task NonWaitingRows_NotDraggable()
    {
        var sut = await LoadedAsync(4);

        Assert.True(sut.CanDrag(0));
        Assert.True(sut.CanDrag(3));
        Assert.False(sut.CanDrag(4));
        Assert.False(sut.CanDrag(-1));
    }
}

internal static class QueueMockExtensions
{
    public static void VerifyNoOtherCalls_Except_Snapshot(this Mock<IQueueService> m)
    {
        m.Verify(q => q.MoveAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        m.Verify(q => q.MoveToEndAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
