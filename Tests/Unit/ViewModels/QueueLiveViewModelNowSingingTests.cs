using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.ReadModels;

namespace MyVocaList.Tests.Unit.ViewModels;

public class QueueLiveViewModelNowSingingTests
{
    private const int EventId = 7;
    private const int SingingId = 42;
    private static readonly DateTime FixedNow = new(2026, 12, 20, 21, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IQueueService> _queue = new();
    private readonly Mock<IEventService> _events = new();
    private readonly Mock<IScreenAwakeService> _awake = new();
    private readonly Mock<ILogger<QueueLiveViewModel>> _logger = new();
    private readonly Mock<MyVocaList.UI.Services.INavigationService> _nav = new();
    private readonly FixedTime _time = new(FixedNow);

    private QueueLiveViewModel CreateSut() => new(_queue.Object, _events.Object, _awake.Object, _time, _logger.Object, new AddSingerSheetViewModel(Mock.Of<IPersonService>(), _queue.Object), new SongPickerSheetViewModel(_queue.Object, Mock.Of<MyVocaList.Domain.RepositoryInterface.ISongRepository>()), Mock.Of<IQueueUndoService>(), _nav.Object);

    private static QueueEntryView Singing(string? title = "Song A", string? artist = "Artist A") =>
        new(SingingId, 1, "Ana", 1, 0, true, title is null ? null : 5, title, artist, FixedNow.AddSeconds(-65), null);

    private void SetupSnapshot(QueueEntryView? singing) =>
        _queue.Setup(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueueSnapshot(EventId, EventStatus.Started, 1, singing, [], [], [], 0, 0, 0,
                TimeSpan.Zero, null, false));

    private async Task<QueueLiveViewModel> LoadedAsync(QueueEntryView? singing)
    {
        SetupSnapshot(singing);
        var sut = CreateSut();
        await sut.LoadAsync(EventId);
        return sut;
    }

    [Theory]
    [InlineData(PromotionOutcome.Promoted, "Next singer is on stage")]
    [InlineData(PromotionOutcome.NothingToPromote, "Nobody is waiting")]
    [InlineData(PromotionOutcome.Blocked, "Event is paused")]
    // [AC] REQ-QUEUE-12: Finish acts on the Now Singing entry and renders the promotion result.
    public async Task Finish_CallsFinishSingerAsync_RendersPromotionResult(PromotionOutcome outcome, string message)
    {
        var sut = await LoadedAsync(Singing());
        var result = new PromotionResult(outcome, null, null, message);
        _queue.Setup(q => q.FinishSingerAsync(SingingId, It.IsAny<CancellationToken>())).ReturnsAsync((true, "ok", result));

        await sut.FinishCommand.ExecuteAsync(null);

        _queue.Verify(q => q.FinishSingerAsync(SingingId, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(message, sut.FeedbackText);
    }

    [Fact]
    // [AC] REQ-QUEUE-30: a non-Ready next singer after Finish raises the decision hook state.
    public async Task Finish_NeedsReadyDecision_SetsCandidateAndAfterFinishTrue_CallsHook()
    {
        var sut = await LoadedAsync(Singing());
        var result = new PromotionResult(PromotionOutcome.NeedsReadyDecision, null, 9, null);
        _queue.Setup(q => q.FinishSingerAsync(SingingId, It.IsAny<CancellationToken>())).ReturnsAsync((true, "ok", result));

        await sut.FinishCommand.ExecuteAsync(null);

        Assert.Equal(9, sut.ReadyCheckCandidateEntryId);
        Assert.True(sut.ReadyCheckAfterFinish);
    }

    [Fact]
    // [AC] REQ-QUEUE-21: Absent marks the Now Singing entry absent via the service.
    public async Task Absent_CallsMarkAbsentAsync()
    {
        var sut = await LoadedAsync(Singing());
        _queue.Setup(q => q.MarkAbsentAsync(SingingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "ok", new PromotionResult(PromotionOutcome.Promoted, 3, null, null)));

        await sut.AbsentCommand.ExecuteAsync(null);

        _queue.Verify(q => q.MarkAbsentAsync(SingingId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(EventStatus.Started, true)]
    [InlineData(EventStatus.Paused, false)]
    // [AC] REQ-QUEUE-07a: while Paused, Finish and Absent of the Now Singing entry are disabled; Change song stays enabled.
    public async Task FinishAbsent_DisabledWhilePaused_ChangeSongStaysEnabled(EventStatus status, bool enabled)
    {
        _queue.Setup(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueueSnapshot(EventId, status, 1, Singing(), [], [], [], 0, 0, 0, TimeSpan.Zero, null, false));
        var sut = CreateSut();
        await sut.LoadAsync(EventId);

        Assert.Equal(enabled, sut.FinishCommand.CanExecute(null));
        Assert.Equal(enabled, sut.AbsentCommand.CanExecute(null));
        Assert.True(sut.ChangeSongCommand.CanExecute(null));
    }

    [Fact]
    // [AC] REQ-QUEUE-34: Change song targets the singing entry.
    public async Task ChangeSong_SetsPickerTargetToSingingEntry()
    {
        var sut = await LoadedAsync(Singing());

        sut.ChangeSongCommand.Execute(null);

        Assert.Equal(SingingId, sut.SongPickerTargetEntryId);
    }

    [Fact]
    // [AC] REQ-QUEUE-12: nobody singing shows the empty stage.
    public async Task NobodySinging_ShowsNobodyOnStage()
    {
        var sut = await LoadedAsync(null);

        Assert.True(sut.IsEmpty);
        Assert.Equal(string.Empty, sut.SingerName);
    }

    [Fact]
    // [AC] REQ-QUEUE-12: no song shows "No song"; singer and timer are shown.
    public async Task NoSong_ShowsNoSongText()
    {
        var sut = await LoadedAsync(Singing(title: null));

        Assert.False(sut.IsEmpty);
        Assert.Equal("Ana", sut.SingerName);
        Assert.Equal("No song", sut.SongText);
        Assert.Equal("1:05", sut.TimerText);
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

    [Fact]
    // [AC] REQ-QUEUE-17: tapping the Now Singing card opens the performance screen for the singing entry
    public async Task Open_WhenSomebodySings_NavigatesToPerformanceWithEventAndEntryId()
    {
        var sut = await LoadedAsync(Singing());

        sut.OpenCommand.Execute(null);

        _nav.Verify(n => n.GoToAsync($"{MyVocaList.Navigation.Routes.QueuePerformance}?eventId={EventId}&entryId={SingingId}"), Times.Once);
    }

    [Fact]
    // [AC] REQ-QUEUE-17: with nobody singing the card tap does nothing
    public async Task Open_WhenNobodySings_DoesNotNavigate()
    {
        var sut = await LoadedAsync(null);

        sut.OpenCommand.Execute(null);

        _nav.Verify(n => n.GoToAsync(It.IsAny<string>()), Times.Never);
    }
}
