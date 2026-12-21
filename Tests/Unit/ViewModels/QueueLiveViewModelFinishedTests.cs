using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.ReadModels;

namespace MyVocaList.Tests.Unit.ViewModels;

public class QueueLiveViewModelFinishedTests
{
    private const int EventId = 7;
    private static readonly DateTime FixedNow = new(2026, 12, 20, 21, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IQueueService> _queue = new();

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

    private static QueueEntryView Row(int id) => new(id, id, $"P{id}", 1, id, false, null, null, null, null, null);

    private async Task<QueueLiveViewModel> LoadedAsync(EventStatus status, int waiting = 3)
    {
        var rows = Enumerable.Range(1, waiting).Select(Row).ToList();
        _queue.Setup(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueueSnapshot(EventId, status, 1, null, rows, [], [], waiting, 0, 0, TimeSpan.Zero, null, false));
        var sut = new QueueLiveViewModel(_queue.Object, Mock.Of<IEventService>(), Mock.Of<IScreenAwakeService>(),
            new FixedTime(FixedNow), Mock.Of<ILogger<QueueLiveViewModel>>(),
            new AddSingerSheetViewModel(Mock.Of<IPersonService>(), _queue.Object),
            new SongPickerSheetViewModel(_queue.Object, Mock.Of<MyVocaList.Domain.RepositoryInterface.ISongRepository>()),
            Mock.Of<IQueueUndoService>(), Mock.Of<MyVocaList.UI.Services.INavigationService>());
        await sut.LoadAsync(EventId);
        return sut;
    }

    [Fact]
    // [AC] REQ-QUEUE-10: while Finished no row can be dragged.
    public async Task CanDrag_Finished_ReturnsFalse()
    {
        var sut = await LoadedAsync(EventStatus.Finished);
        Assert.True(sut.IsFinished);
        Assert.False(sut.CanDrag(0));
    }

    [Fact]
    // [AC] REQ-QUEUE-10: dragging stays allowed while Started.
    public async Task CanDrag_Started_ReturnsTrue()
    {
        var sut = await LoadedAsync(EventStatus.Started);
        Assert.False(sut.IsFinished);
        Assert.True(sut.CanDrag(0));
    }

    [Fact]
    // [AC] REQ-QUEUE-10: the Ready tap does nothing while Finished.
    public async Task ToggleReady_Finished_DoesNotCallService()
    {
        var sut = await LoadedAsync(EventStatus.Finished);

        await sut.ToggleReadyCommand.ExecuteAsync(sut.UpNext[0]);

        _queue.Verify(q => q.SetReadyAsync(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-QUEUE-10: Absent and Move to end swipe actions do nothing while Finished.
    public async Task SwipeActions_Finished_DoNotCallService()
    {
        var sut = await LoadedAsync(EventStatus.Finished);

        await sut.AbsentRowCommand.ExecuteAsync(sut.UpNext[1]);
        await sut.MoveToEndRowCommand.ExecuteAsync(sut.UpNext[1]);

        _queue.Verify(q => q.MarkAbsentAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        _queue.Verify(q => q.MoveToEndAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-QUEUE-10: a drop does nothing while Finished.
    public async Task Drop_Finished_DoesNotCallService()
    {
        var sut = await LoadedAsync(EventStatus.Finished);

        await sut.DropAsync(0, 2);

        _queue.Verify(q => q.MoveAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-QUEUE-10: behaviour while Started is unchanged.
    public async Task RowActions_Started_StillCallService()
    {
        var sut = await LoadedAsync(EventStatus.Started);
        _queue.Setup(q => q.SetReadyAsync(1, true, It.IsAny<CancellationToken>())).ReturnsAsync((true, string.Empty));
        _queue.Setup(q => q.MoveToEndAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync((true, string.Empty));

        await sut.ToggleReadyCommand.ExecuteAsync(sut.UpNext[0]);
        await sut.MoveToEndRowCommand.ExecuteAsync(sut.UpNext[1]);

        _queue.Verify(q => q.SetReadyAsync(1, true, It.IsAny<CancellationToken>()), Times.Once);
        _queue.Verify(q => q.MoveToEndAsync(2, It.IsAny<CancellationToken>()), Times.Once);
    }
}
