using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.ReadModels;

namespace MyVocaList.Tests.Unit.ViewModels;

public class QueueLiveViewModelUndoTests
{
    private const int EventId = 7;
    private static readonly DateTime FixedNow = new(2026, 12, 20, 21, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IQueueService> _queue = new();
    private readonly Mock<IEventService> _events = new();
    private readonly Mock<IQueueUndoService> _undo = new();
    private readonly FixedTime _time = new(FixedNow);

    private static QueueEntryView Entry(int id) => new(id, 1, "P" + id, 1, 0, false, null, null, null, null, null);

    private void Snapshot(EventStatus status, bool canUndo, bool singing = false, int waiting = 2) =>
        _queue.Setup(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueueSnapshot(EventId, status, 1, singing ? Entry(1) : null,
                Enumerable.Range(10, waiting).Select(Entry).ToList(), [], [], waiting, 0, 0, TimeSpan.Zero, null, canUndo));

    private async Task<QueueLiveViewModel> OpenedAsync(EventStatus status, bool canUndo, bool singing = false)
    {
        Snapshot(status, canUndo, singing);
        var sut = new QueueLiveViewModel(_queue.Object, _events.Object, Mock.Of<IScreenAwakeService>(), _time,
            Mock.Of<ILogger<QueueLiveViewModel>>(),
            new AddSingerSheetViewModel(Mock.Of<IPersonService>(), _queue.Object),
            new SongPickerSheetViewModel(_queue.Object, Mock.Of<MyVocaList.Domain.RepositoryInterface.ISongRepository>()),
            _undo.Object, Mock.Of<MyVocaList.UI.Services.INavigationService>());
        await sut.LoadAsync(EventId);
        return sut;
    }

    [Theory]
    // [AC] REQ-QUEUE-37: Undo is enabled only while an undo target exists.
    [InlineData(true)]
    [InlineData(false)]
    public async Task UndoButton_EnabledOnlyWhenCanUndo(bool canUndo)
    {
        var sut = await OpenedAsync(EventStatus.Started, canUndo);

        Assert.Equal(canUndo, sut.CanUndo);
        Assert.Equal(canUndo, sut.UndoCommand.CanExecute(null));
    }

    [Fact]
    // [AC] REQ-QUEUE-39: Undo reverts through the undo service and refreshes the snapshot.
    public async Task Undo_CallsUndoAsync_RefreshesSnapshot()
    {
        var sut = await OpenedAsync(EventStatus.Started, true);
        _undo.Setup(u => u.UndoAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync((true, ""));
        Snapshot(EventStatus.Started, false);

        await sut.UndoCommand.ExecuteAsync(null);

        _undo.Verify(u => u.UndoAsync(EventId, It.IsAny<CancellationToken>()), Times.Once);
        Assert.False(sut.CanUndo);
    }

    [Fact]
    // [AC] REQ-QUEUE-39a: a refused undo while Paused shows the message in the feedback line.
    public async Task Undo_Paused_ShowsResumeTheEventFirst()
    {
        var sut = await OpenedAsync(EventStatus.Paused, true);
        _undo.Setup(u => u.UndoAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync((false, "Resume the event first"));

        await sut.UndoCommand.ExecuteAsync(null);

        Assert.Equal("Resume the event first", sut.FeedbackText);
    }

    [Fact]
    // [AC] REQ-QUEUE-10, REQ-QUEUE-40: Finished disables every mutating control and hides Undo.
    public async Task Finished_AllMutatingControlsDisabled_IncludingUndo_UndoHidden()
    {
        var sut = await OpenedAsync(EventStatus.Finished, false);

        Assert.False(sut.IsPrimaryEnabled);
        Assert.False(sut.IsPauseVisible);
        Assert.False(sut.IsResumeVisible);
        Assert.False(sut.IsEndEventVisible);
        Assert.False(sut.IsUndoVisible);
        Assert.False(sut.UndoCommand.CanExecute(null));
    }

    [Fact]
    // [AC] REQ-QUEUE-07a: Paused blocks Finish/promotion controls and keeps Resume and Add singer.
    public async Task Paused_DisablesPrimary_ShowsResumeAndAddSinger_ReadyCommandExists()
    {
        var sut = await OpenedAsync(EventStatus.Paused, false, singing: true);

        Assert.False(sut.IsPrimaryEnabled);
        Assert.True(sut.IsResumeVisible);
        Assert.True(sut.IsAddSingerVisible);
        Assert.True(sut.ToggleReadyCommand != null);
    }

    [Theory]
    // [AC] REQ-QUEUE-15: Add singer is visible in every status except Finished.
    [InlineData(EventStatus.Created, true)]
    [InlineData(EventStatus.Started, true)]
    [InlineData(EventStatus.Paused, true)]
    [InlineData(EventStatus.Finished, false)]
    public async Task AddSingerButton_VisibleExceptWhenFinished(EventStatus status, bool visible)
    {
        var sut = await OpenedAsync(status, false);

        Assert.Equal(visible, sut.IsAddSingerVisible);
    }

    private sealed class FixedTime(DateTime utcNow) : TimeProvider { public override DateTimeOffset GetUtcNow() => utcNow; }
}
