using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.ReadModels;
using MyVocaList.Navigation;
using MyVocaList.UI.Services;

namespace MyVocaList.Tests.Unit.ViewModels;

public class QueuePerformanceViewModelTests
{
    private const int EventId = 7;
    private const int EntryId = 42;
    private static readonly DateTime FixedNow = new(2026, 12, 20, 21, 0, 0, DateTimeKind.Utc);

    private sealed class FixedTime(DateTime utcNow) : TimeProvider { public override DateTimeOffset GetUtcNow() => utcNow; }

    private readonly Mock<IQueueService> _queue = new();
    private readonly Mock<IEventService> _events = new();
    private readonly Mock<ISongService> _songs = new();
    private readonly Mock<IQueueEntryRepository> _entries = new(MockBehavior.Strict);
    private readonly Mock<INavigationService> _nav = new();

    private async Task<QueuePerformanceViewModel> LoadedAsync(QueueMode mode, int? songId, string? videoId = null, string? lyrics = null)
    {
        _events.Setup(e => e.GetAsync(EventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "ok", new Event { Name = "Night", Venue = null!, Mode = mode }));
        var entry = new QueueEntryView(EntryId, 1, "Ana", 1, 0, true, songId, songId is null ? null : "Song A", "Artist A", FixedNow, null);
        _queue.Setup(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueueSnapshot(EventId, EventStatus.Started, 1, entry, [], [], [], 0, 0, 0, TimeSpan.Zero, null, false));
        if (songId is { } id)
        {
            _entries.Setup(r => r.PickVideoIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(videoId);
            _songs.Setup(s => s.GetSongByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(new Song { Title = "Song A", Lyrics = lyrics });
        }
        var sut = new QueuePerformanceViewModel(_queue.Object, _events.Object, _songs.Object, _entries.Object,
            _nav.Object, new FixedTime(FixedNow)) { EventIdRaw = EventId.ToString(), EntryIdRaw = EntryId.ToString() };
        await sut.LoadAsync();
        return sut;
    }

    [Fact]
    // [AC] REQ-QUEUE-54: the video picked by the repository is passed to the player route as v.
    public async Task Mechanical_SongWithVideo_NavigatesToYouTubePlayerWithVideoIdFromPick()
    {
        var sut = await LoadedAsync(QueueMode.MechanicalKaraoke, 5, "abc123XYZ_-");
        await sut.OpenVideoCommand.ExecuteAsync(null);
        Assert.True(sut.HasVideo);
        _nav.Verify(n => n.GoToAsync($"{Routes.YouTubePlayer}?v=abc123XYZ_-"), Times.Once);
    }

    [Fact]
    // [AC] REQ-QUEUE-17a: no song in Mechanical Karaoke shows "No video".
    public async Task Mechanical_NoSong_ShowsNoVideo()
    {
        var sut = await LoadedAsync(QueueMode.MechanicalKaraoke, null);
        Assert.Equal("No video", sut.FallbackText);
        Assert.False(sut.HasVideo);
    }

    [Fact]
    // [AC] REQ-QUEUE-17a: a song without a video shows "No video" and opens nothing.
    public async Task Mechanical_SongWithoutVideo_ShowsNoVideo()
    {
        var sut = await LoadedAsync(QueueMode.MechanicalKaraoke, 5, null);
        await sut.OpenVideoCommand.ExecuteAsync(null);
        Assert.Equal("No video", sut.FallbackText);
        _nav.Verify(n => n.GoToAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-QUEUE-17: Bandoke shows the song and the lyrics area, no video panel.
    public async Task Bandoke_ShowsSongAndLyricsArea_NoVideoPanel()
    {
        var sut = await LoadedAsync(QueueMode.Bandoke, 5, "abc123XYZ_-", "la la");
        Assert.True(sut.ShowLyricsArea);
        Assert.Equal("la la", sut.LyricsText);
        Assert.Equal("Song A - Artist A", sut.SongText);
        Assert.False(sut.HasVideo);
        _entries.Verify(r => r.PickVideoIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-QUEUE-17a: no song in Bandoke shows "No song selected".
    public async Task Bandoke_NoSong_ShowsNoSongSelected()
    {
        var sut = await LoadedAsync(QueueMode.Bandoke, null);
        Assert.Equal("No song selected", sut.FallbackText);
        Assert.False(sut.ShowLyricsArea);
    }

    [Fact]
    // [AC] REQ-QUEUE-17a: Finish, Absent and Change song still work without a song.
    public async Task Buttons_StillCallFinishAbsentChangeSong_WithoutSong()
    {
        var sut = await LoadedAsync(QueueMode.MechanicalKaraoke, null);
        var result = new PromotionResult(PromotionOutcome.Promoted, null, null, "ok");
        _queue.Setup(q => q.FinishSingerAsync(EntryId, It.IsAny<CancellationToken>())).ReturnsAsync((true, "ok", result));
        _queue.Setup(q => q.MarkAbsentAsync(EntryId, It.IsAny<CancellationToken>())).ReturnsAsync((true, "ok", result));
        int? requested = null;
        sut.ChangeSongRequested += id => requested = id;

        await sut.FinishCommand.ExecuteAsync(null);
        await sut.AbsentCommand.ExecuteAsync(null);
        sut.ChangeSongCommand.Execute(null);

        _queue.Verify(q => q.FinishSingerAsync(EntryId, It.IsAny<CancellationToken>()), Times.Once);
        _queue.Verify(q => q.MarkAbsentAsync(EntryId, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(EntryId, requested);
    }

    [Theory]
    [InlineData(EventStatus.Started, true)]
    [InlineData(EventStatus.Paused, false)]
    // [AC] REQ-QUEUE-07a: while Paused, Finish and Absent are disabled on the performance screen; Change song stays enabled.
    public async Task FinishAbsent_DisabledWhilePaused_ChangeSongStaysEnabled(EventStatus status, bool enabled)
    {
        _events.Setup(e => e.GetAsync(EventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "ok", new Event { Name = "Night", Venue = null!, Mode = QueueMode.MechanicalKaraoke, Status = status, PausedAt = FixedNow }));
        var entry = new QueueEntryView(EntryId, 1, "Ana", 1, 0, true, null, null, null, FixedNow, null);
        _queue.Setup(q => q.GetSnapshotAsync(EventId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QueueSnapshot(EventId, status, 1, entry, [], [], [], 0, 0, 0, TimeSpan.Zero, null, false));
        var sut = new QueuePerformanceViewModel(_queue.Object, _events.Object, _songs.Object, _entries.Object,
            _nav.Object, new FixedTime(FixedNow)) { EventIdRaw = EventId.ToString(), EntryIdRaw = EntryId.ToString() };
        await sut.LoadAsync();

        Assert.Equal(enabled, sut.FinishCommand.CanExecute(null));
        Assert.Equal(enabled, sut.AbsentCommand.CanExecute(null));
        Assert.True(sut.ChangeSongCommand.CanExecute(null));
    }

    [Fact]
    // [AC] REQ-QUEUE-17: returning restores the live screen without any mutating service call.
    public async Task Return_DoesNotAlterState()
    {
        var sut = await LoadedAsync(QueueMode.MechanicalKaraoke, 5, "abc123XYZ_-");
        await sut.ReturnCommand.ExecuteAsync(null);
        _nav.Verify(n => n.GoBackAsync(), Times.Once);
        _queue.Verify(q => q.FinishSingerAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        _queue.Verify(q => q.MarkAbsentAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        _queue.Verify(q => q.SetSongAsync(It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-QUEUE-54: the queue only reads; the repository is strict and only PickVideoIdAsync is set up.
    public async Task QueueNeverUpdatesPlayCount()
    {
        var sut = await LoadedAsync(QueueMode.MechanicalKaraoke, 5, "abc123XYZ_-");
        await sut.OpenVideoCommand.ExecuteAsync(null);
        _entries.Verify(r => r.PickVideoIdAsync(5, It.IsAny<CancellationToken>()), Times.Once);
        _entries.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true, "True")]
    [InlineData(false, "False")]
    // [AC] REQ-QUEUE-17c: a NeedsReadyDecision outcome returns to the live screen carrying the candidate and the Finish flag.
    public async Task Promotion_NeedsReadyDecision_ReturnsToLiveWithCandidateAndFlag(bool afterFinish, string flag)
    {
        var sut = await LoadedAsync(QueueMode.MechanicalKaraoke, null);
        var needs = new PromotionResult(PromotionOutcome.NeedsReadyDecision, null, 9, null);
        _queue.Setup(q => q.FinishSingerAsync(EntryId, It.IsAny<CancellationToken>())).ReturnsAsync((true, "", needs));
        _queue.Setup(q => q.MarkAbsentAsync(EntryId, It.IsAny<CancellationToken>())).ReturnsAsync((true, "", needs));

        await (afterFinish ? sut.FinishCommand : sut.AbsentCommand).ExecuteAsync(null);

        _nav.Verify(n => n.GoToAsync($"..?readyCandidate=9&readyAfterFinish={flag}"), Times.Once);
        _nav.Verify(n => n.GoBackAsync(), Times.Never);
    }
}
