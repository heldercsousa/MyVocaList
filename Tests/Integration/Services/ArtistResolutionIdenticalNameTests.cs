using MyVocaList.Domain.Resolution;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Services;

/// <summary>BUG-098: an identical artist name must resolve silently to the existing artist, never raise the similar-artist sheet.</summary>
public class ArtistResolutionIdenticalNameTests
{
    // [AC] REQ-SFT-18.1 / REQ-SFT-52: an exact collated match is reused silently.
    [Theory]
    [InlineData("Guns N' Roses", "Guns N' Roses")]
    [InlineData("Guns N' Roses", "Guns N’ Roses")]
    [InlineData("Guns N’ Roses", "Guns N' Roses")]
    public async Task ResolveAsync_IdenticalNameWithApostrophe_IsExactLocalMatch(string stored, string typed)
    {
        await using var host = UnitOfWorkTestHost.Create();
        var artist = new Artist { Name = stored };
        host.Db.Artists.Add(artist);
        await host.Db.SaveChangesAsync();

        var result = await host.Resolve<IArtistResolutionService>()
            .ResolveAsync(new ArtistCandidate(typed, null, null));

        Assert.Equal(ResolutionKind.ExactLocalMatch, result.Kind);
        Assert.Equal(artist.Id, result.ExactMatchArtistId);
    }
}
