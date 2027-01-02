using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.ReadModels;

namespace MyVocaList.Tests.Unit.ViewModels;

public class QueueLiveViewModelSheetsTests
{
    private const int EventId = 7;
    private static readonly DateTime FixedNow = new(2026, 12, 20, 21, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IQueueService> _queue = new();
    private readonly Mock<IEventService> _events = new();
    private readonly Mock<IScreenAwakeService> _awake = new();
    private readonly Mock<ILogger<QueueLiveViewModel>> _logger = new();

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

    private async Task<QueueLiveViewModel> LoadedAsync(QueueEntryView? singing = null, params QueueEntryView[] waiting)
    {
        _queue.Setup(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueueSnapshot(EventId, EventStatus.Started, 1, singing, waiting, [], [], waiting.Length, 0, 0,
                TimeSpan.Zero, null, false));
        var sut = new QueueLiveViewModel(_queue.Object, _events.Object, _awake.Object, new FixedTime(FixedNow), _logger.Object,
            new AddSingerSheetViewModel(Mock.Of<IPersonService>(), _queue.Object),
            new SongPickerSheetViewModel(_queue.Object, Mock.Of<ISongRepository>()), Mock.Of<IQueueUndoService>(), Mock.Of<MyVocaList.UI.Services.INavigationService>());
        await sut.LoadAsync(EventId);
        return sut;
    }

    [Fact]
    // [AC] REQ-QUEUE-25: the Add singer button opens the Add-singer sheet.
    public async Task AddSinger_Tapped_OpensAddSingerSheet()
    {
        var sut = await LoadedAsync();

        sut.AddSingerCommand.Execute(null);

        Assert.True(sut.AddSingerSheet.IsOpen);
    }

    [Fact]
    // [AC] REQ-QUEUE-34: Change song on Now Singing opens the picker for the singing entry.
    public async Task ChangeSong_OpensPickerForNowSinging()
    {
        var sut = await LoadedAsync(Row(42));

        sut.ChangeSongCommand.Execute(null);

        Assert.True(sut.SongPicker.IsOpen);
        Assert.Equal(42, sut.SongPicker.TargetEntryId);
    }

    [Fact]
    // [AC] REQ-QUEUE-34: OpenedFromWaitingRowSongArea - a Waiting row's song area opens the picker for that entry.
    public async Task OpenedFromWaitingRowSongArea_OpensPickerForThatEntry()
    {
        var sut = await LoadedAsync(null, Row(1), Row(2));

        sut.ChangeRowSongCommand.Execute(Row(2));

        Assert.True(sut.SongPicker.IsOpen);
        Assert.Equal(2, sut.SongPicker.TargetEntryId);
    }

    [Fact]
    // [AC] REQ-QUEUE-34: a saved song reloads the queue.
    public async Task SongSaved_RefreshesQueue()
    {
        _queue.Setup(q => q.SetSongAsync(1, null, It.IsAny<CancellationToken>())).ReturnsAsync((true, "ok"));
        var sut = await LoadedAsync(null, Row(1));
        sut.SongPicker.OpenFor(1);

        await sut.SongPicker.NoSongCommand.ExecuteAsync(null);
        await sut.PendingSheetRefresh;

        _queue.Verify(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    private async Task AssertBackClosesAsync(Action<QueueLiveViewModel> open, Func<QueueLiveViewModel, bool> isOpen)
    {
        var sut = await LoadedAsync(null, Row(1));
        open(sut);
        Assert.True(isOpen(sut));
        _queue.Invocations.Clear();
        _events.Invocations.Clear();

        var handled = sut.HandleBack();

        Assert.True(handled);
        Assert.False(isOpen(sut));
        _queue.VerifyNoOtherCalls();
        _events.VerifyNoOtherCalls();
    }

    [Fact]
    // [AC] REQ-QUEUE-17d: Back closes the Add-singer sheet and changes nothing else.
    public Task HandleBack_AddSingerSheetOpen_ClosesItAndReturnsTrue() =>
        AssertBackClosesAsync(s => s.AddSingerCommand.Execute(null), s => s.AddSingerSheet.IsOpen);

    [Fact]
    // [AC] REQ-QUEUE-17d: Back closes the Song-picker sheet and changes nothing else.
    public Task HandleBack_SongPickerOpen_ClosesItAndReturnsTrue() =>
        AssertBackClosesAsync(s => s.SongPicker.OpenFor(1), s => s.SongPicker.IsOpen);

    [Fact]
    // [AC] REQ-QUEUE-17d: Back closes the Ready-check sheet and changes nothing else.
    public Task HandleBack_ReadyCheckSheetOpen_ClosesItAndReturnsTrue() =>
        AssertBackClosesAsync(s => s.IsReadyCheckSheetOpen = true, s => s.IsReadyCheckSheetOpen);

    [Fact]
    // [AC] REQ-QUEUE-17d: Back closes the End-event question and changes nothing else.
    public Task HandleBack_EndEventSheetOpen_ClosesItAndReturnsTrue() =>
        AssertBackClosesAsync(s => s.IsEndEventSheetOpen = true, s => s.IsEndEventSheetOpen);

    [Fact]
    // [AC] REQ-QUEUE-17d: with no sheet open, Back is not handled and leaves the live screen.
    public async Task HandleBack_NoSheetOpen_ReturnsFalse()
    {
        var sut = await LoadedAsync(null, Row(1));

        Assert.False(sut.HandleBack());
    }
}
