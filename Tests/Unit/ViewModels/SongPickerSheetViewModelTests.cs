using MyVocaList.Contracts.DTOs.List;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.UI.ViewModels;

namespace MyVocaList.Tests.Unit.ViewModels;

public class SongPickerSheetViewModelTests
{
    private readonly Mock<IQueueService> _queue = new();
    private readonly Mock<ISongRepository> _songs = new();

    private SongPickerSheetViewModel Create() => new(_queue.Object, _songs.Object);

    private static SongListItemDto Song(int id, string title) => new(id, title, 1, "Artist", null);

    [Fact]
    // [AC] REQ-QUEUE-34: the picker filters the catalog by title or artist through the repository picker search.
    public async Task Filter_ByTitleOrArtist_CallsPickerSearch()
    {
        _songs.Setup(s => s.SearchForPickerAsync("abba", SongPickerSheetViewModel.MaxResults, It.IsAny<CancellationToken>()))
            .ReturnsAsync([Song(1, "Waterloo")]);
        var sut = Create();
        sut.Query = "abba";

        await sut.SearchAsync();

        _songs.Verify(s => s.SearchForPickerAsync("abba", SongPickerSheetViewModel.MaxResults, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Single(sut.Results);
    }

    [Fact]
    // [AC] REQ-QUEUE-34: choosing a song links it to the target entry and closes the sheet.
    public async Task Pick_CallsSetSongAsync()
    {
        _queue.Setup(q => q.SetSongAsync(5, 42, It.IsAny<CancellationToken>())).ReturnsAsync((true, "ok"));
        var sut = Create();
        sut.OpenFor(5);

        await sut.PickCommand.ExecuteAsync(Song(42, "Waterloo"));

        _queue.Verify(q => q.SetSongAsync(5, 42, It.IsAny<CancellationToken>()), Times.Once);
        Assert.False(sut.IsOpen);
    }

    [Fact]
    // [AC] REQ-QUEUE-35: "No song" clears the link (song is optional).
    public async Task NoSong_CallsSetSongAsyncNull()
    {
        _queue.Setup(q => q.SetSongAsync(5, null, It.IsAny<CancellationToken>())).ReturnsAsync((true, "ok"));
        var sut = Create();
        sut.OpenFor(5);

        await sut.NoSongCommand.ExecuteAsync(null);

        _queue.Verify(q => q.SetSongAsync(5, null, It.IsAny<CancellationToken>()), Times.Once);
        Assert.False(sut.IsOpen);
    }

    [Fact]
    // [AC] REQ-QUEUE-34: opened from a Waiting row's song area, the sheet targets that entry.
    public async Task OpenedFromWaitingRowSongArea_TargetsThatEntry()
    {
        _queue.Setup(q => q.SetSongAsync(9, 3, It.IsAny<CancellationToken>())).ReturnsAsync((true, "ok"));
        var sut = Create();

        sut.OpenFor(9);
        await sut.PickCommand.ExecuteAsync(Song(3, "X"));

        Assert.Equal(9, sut.TargetEntryId);
        _queue.Verify(q => q.SetSongAsync(9, 3, It.IsAny<CancellationToken>()), Times.Once);
    }
}
