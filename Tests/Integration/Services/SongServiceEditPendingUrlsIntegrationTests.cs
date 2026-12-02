using MyVocaList.Domain.Resolution;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Services;

/// <summary>BUG-095: edit-mode Save stores the form's pending karaoke links with the other changes.</summary>
public class SongServiceEditPendingUrlsIntegrationTests
{
    // [AC] REQ-MSRC-24: Save in edit mode stores the pending links with the other changes; a duplicate or invalid link is skipped.
    [Fact]
    public async Task SaveFromFormAsync_EditMode_PersistsPendingUrlsSkippingDuplicatesAndInvalid()
    {
        await using var host = UnitOfWorkTestHost.Create();
        var artistService = host.Resolve<IArtistService>();
        var (okArtist, artistMessage, artist) = await artistService.CreateArtistAsync("Pending Url Artist");
        Assert.True(okArtist, artistMessage);
        var songService = host.Resolve<ISongService>();
        var (created, createMessage, song) = await songService.CreateSongAsync(artist!.Id, "Pending Url Song", ct: CancellationToken.None);
        Assert.True(created, createMessage);

        var request = new SongFormSaveRequest(
            song!.Id, "Pending Url Song", null, artist.Id, null, null, null,
            new[]
            {
                "https://youtu.be/dQw4w9WgXcQ",
                "https://www.youtube.com/watch?v=dQw4w9WgXcQ",
                "not a link"
            },
            new ArtistDecision.None(), SongDecision.None);

        var result = await songService.SaveFromFormAsync(request, CancellationToken.None);

        Assert.Equal(SongFormSaveKind.Saved, result.Kind);
        var urls = await host.Resolve<ISongKaraokeUrlRepository>().GetBySongIdAsync(song.Id, CancellationToken.None);
        var single = Assert.Single(urls);
        Assert.Equal("dQw4w9WgXcQ", single.VideoId);
    }
}
