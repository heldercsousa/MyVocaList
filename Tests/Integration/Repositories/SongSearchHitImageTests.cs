using Microsoft.EntityFrameworkCore;
using MyVocaList.Domain.Entity;
using MyVocaList.Infra;
using MyVocaList.Infra.Repository;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Repositories;

/// <summary>
/// T2: every SongSearchHit builder fills ImageUrl (song) and ArtistImageUrl (original artist):
/// the raw-SQL FTS search (global and per artist), the EF prefix fallback, and the dedup lookups.
/// Real SQLite temp file, schema built with MigrateAsync so the SongSearch index and triggers exist.
/// </summary>
public class SongSearchHitImageTests : IAsyncLifetime
{
    private const string CoverUrl = "https://e.test/cover.jpg";
    private const string ArtistPictureUrl = "https://e.test/artist.jpg";

    private AppDbContext _db;
    private SongRepository _repo;
    private Artist _gunsArtist;

    public async Task InitializeAsync()
    {
        _db = TestDbContextFactory.Create();
        await _db.Database.MigrateAsync();
        _repo = new SongRepository(_db);

        _gunsArtist = await SeedArtistAsync("Guns N' Roses", ArtistPictureUrl);
        var abba = await SeedArtistAsync("ABBA", null);

        _db.Songs.AddRange(
            MakeSong(_gunsArtist.Id, "Don't Cry", CoverUrl, "Deezer", "3135556"),
            MakeSong(abba.Id, "Abba Song", null),
            MakeSong(abba.Id, "Abba Cover", CoverUrl));
        await _db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await _db.DeleteTestDatabaseAsync();
        await _db.DisposeAsync();
    }

    // [AC] REQ-ART-06: every search and lookup hit carries the song image and the original artist image
    // (global and artist-scoped FTS, EF prefix fallback, external-id lookup, title and artist lookup)
    [Fact]
    public async Task SearchAndLookupHits_CarryImageUrlsFromEveryBuilder()
    {
        // FTS (raw SQL), global.
        var ftsHits = await _repo.SearchTitleCandidatesAsync("dont cry", 50, CancellationToken.None);
        var ftsHit = ftsHits.Single(h => h.Title == "Don't Cry");
        Assert.Equal(CoverUrl, ftsHit.ImageUrl);
        Assert.Equal(ArtistPictureUrl, ftsHit.ArtistImageUrl);

        // FTS (raw SQL), artist-scoped.
        var scopedHits = await _repo.SearchTitleCandidatesForArtistAsync(
            _gunsArtist.Id, "dont cry", 50, CancellationToken.None);
        var scopedHit = Assert.Single(scopedHits);
        Assert.Equal(CoverUrl, scopedHit.ImageUrl);
        Assert.Equal(ArtistPictureUrl, scopedHit.ArtistImageUrl);

        // EF prefix fallback: the stored song image is kept, and there is no artist image to add.
        var prefixHits = await _repo.SearchTitleCandidatesAsync("ab", 50, CancellationToken.None);
        var prefixHit = prefixHits.Single(h => h.Title == "Abba Cover");
        Assert.Equal(CoverUrl, prefixHit.ImageUrl);
        Assert.Null(prefixHit.ArtistImageUrl);

        // External-id lookup (feeds promoted suggestion rows).
        var externalHit = Assert.Single(await _repo.FindByExternalIdsAsync("Deezer", ["3135556"], CancellationToken.None));
        Assert.Equal(CoverUrl, externalHit.ImageUrl);
        Assert.Equal(ArtistPictureUrl, externalHit.ArtistImageUrl);

        // Collated title and artist lookup (feeds promoted suggestion rows).
        var nameHit = Assert.Single(await _repo.FindByTitleAndArtistNamesAsync(
            [("DON'T CRY", "guns n' roses")], CancellationToken.None));
        Assert.Equal(CoverUrl, nameHit.ImageUrl);
        Assert.Equal(ArtistPictureUrl, nameHit.ArtistImageUrl);
    }

    private async Task<Artist> SeedArtistAsync(string name, string? imageUrl)
    {
        var artist = new Artist
        {
            Name = name,
            ImageUrl = imageUrl,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Artists.Add(artist);
        await _db.SaveChangesAsync();
        return artist;
    }

    private static Song MakeSong(int artistId, string title, string? imageUrl,
        string? provider = null, string? externalId = null) => new()
    {
        ArtistId = artistId,
        Title = title,
        ImageUrl = imageUrl,
        ExternalProvider = provider,
        ExternalId = externalId,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };
}
