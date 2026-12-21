using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.ReadModels;

namespace MyVocaList.Tests.Unit.ViewModels;

public class QueueLiveViewModelEndEventTests
{
    private const int EventId = 7;
    private static readonly DateTime FixedNow = new(2026, 12, 20, 21, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IQueueService> _queue = new();
    private readonly Mock<IEventService> _events = new();
    private readonly Mock<IQueueUndoService> _undo = new();
    private readonly Mock<IScreenAwakeService> _awake = new();
    private readonly Mock<ILogger<QueueLiveViewModel>> _logger = new();
    private readonly FixedTime _time = new(FixedNow);

    private async Task<QueueLiveViewModel> LoadedAsync()
    {
        _queue.Setup(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueueSnapshot(EventId, EventStatus.Started, 1, null, [], [], [], 0, 0, 0,
                TimeSpan.Zero, null, false));
        var sut = new QueueLiveViewModel(_queue.Object, _events.Object, _awake.Object, _time, _logger.Object, new AddSingerSheetViewModel(Mock.Of<IPersonService>(), _queue.Object), new SongPickerSheetViewModel(_queue.Object, Mock.Of<MyVocaList.Domain.RepositoryInterface.ISongRepository>()), _undo.Object, Mock.Of<MyVocaList.UI.Services.INavigationService>());
        await sut.LoadAsync(EventId);
        return sut;
    }

    [Fact]
    // [AC] REQ-QUEUE-09: confirming the End event sheet finishes the event and refreshes.
    public async Task EndEvent_Confirmed_CallsFinishAsync_ThenReadOnly()
    {
        var sut = await LoadedAsync();
        _events.Setup(e => e.FinishAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync((true, "ok", (Event?)null));

        sut.EndEventCommand.Execute(null);
        Assert.True(sut.IsEndEventSheetOpen);
        await sut.ConfirmEndEventCommand.ExecuteAsync(null);

        _events.Verify(e => e.FinishAsync(EventId, It.IsAny<CancellationToken>()), Times.Once);
        _queue.Verify(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        Assert.False(sut.IsEndEventSheetOpen);
    }

    [Fact]
    // [AC] REQ-QUEUE-40: ending the event clears the undo target
    public async Task EndEvent_Confirmed_ClearsUndoTarget()
    {
        var sut = await LoadedAsync();
        _events.Setup(e => e.FinishAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync((true, "ok", (Event?)null));

        await sut.ConfirmEndEventCommand.ExecuteAsync(null);

        _undo.Verify(u => u.Clear(EventId), Times.Once);
    }

    [Fact]
    // [AC] REQ-QUEUE-40: a refused end leaves the undo target alone
    public async Task EndEvent_Refused_DoesNotClearUndoTarget()
    {
        var sut = await LoadedAsync();
        _events.Setup(e => e.FinishAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync((false, "no", (Event?)null));

        await sut.ConfirmEndEventCommand.ExecuteAsync(null);

        _undo.Verify(u => u.Clear(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-QUEUE-09: dismissing the sheet ends nothing.
    public async Task EndEvent_Cancelled_NoCall()
    {
        var sut = await LoadedAsync();

        sut.EndEventCommand.Execute(null);
        sut.CancelEndEventCommand.Execute(null);

        _events.Verify(e => e.FinishAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.False(sut.IsEndEventSheetOpen);
    }

    [Fact]
    // [AC] REQ-QUEUE-09: a service refusal is shown through the feedback line; the sheet still closes.
    public async Task EndEvent_Refused_ShowsRefusalMessage_AndClosesSheet()
    {
        var sut = await LoadedAsync();
        _events.Setup(e => e.FinishAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync((false, "Cannot end event", (Event?)null));

        sut.EndEventCommand.Execute(null);
        await sut.ConfirmEndEventCommand.ExecuteAsync(null);

        Assert.Equal("Cannot end event", sut.FeedbackText);
        Assert.False(sut.IsEndEventSheetOpen);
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
