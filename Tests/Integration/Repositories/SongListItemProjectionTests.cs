using Microsoft.EntityFrameworkCore;
using MyVocaList.Domain.Entity;
using MyVocaList.Infra;
using MyVocaList.Infra.Repository;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Repositories;

/// <summary>
/// T2: list projections of SongRepository.GetPagedAsync and CatalogRepository.GetPagedByArtistAsync
/// carry the row image (song image, else artist image). Real SQLite, MigrateAsync.
/// </summary>
public class SongListItemProjectionTests : IAsyncLifetime
{
    private const string CoverUrl = "https://e.test/cover.jpg";
    private const string ArtistPictureUrl = "https://e.test/artist.jpg";

    private AppDbContext _db;
    private SongRepository _songs;
    private CatalogRepository _catalog;

    public async Task InitializeAsync()
    {
        _db = TestDbContextFactory.Create();
        await _db.Database.MigrateAsync();
        _songs = new SongRepository(_db);
        _catalog = new CatalogRepository(_db);
    }

    public async Task DisposeAsync()
    {
        await _db.DeleteTestDatabaseAsync();
        await _db.DisposeAsync();
    }

    // [AC] REQ-ART-19: a row shows the song image when the song has one, else the artist image, on the list, search and prefix paths
    [Fact]
    public async Task GetPagedAsync_RowImage_SongImageElseArtistImage_OnEveryListPath()
    {
        var artist = await SeedArtistAsync("Artist With Picture", ArtistPictureUrl);
        await SeedSongAsync(artist.Id, "Song With Cover", CoverUrl);
        await SeedSongAsync(artist.Id, "Song Without Cover", null);
        await SeedSongAsync(artist.Id, "Wonderwall", null);
        await SeedSongAsync(artist.Id, "Zz Song", null);

        // Unfiltered list: each row shows its own image or the artist image.
        var (all, _) = await _songs.GetPagedAsync(1, 20, null, CancellationToken.None);
        var imageByTitle = all.ToDictionary(i => i.Title, i => i.ImageUrl);
        Assert.Equal(CoverUrl, imageByTitle["Song With Cover"]);
        Assert.Equal(ArtistPictureUrl, imageByTitle["Song Without Cover"]);

        // Full-text search path.
        var (search, _) = await _songs.GetPagedAsync(1, 20, "Wonderwall", CancellationToken.None);
        Assert.Equal(ArtistPictureUrl, search.Single().ImageUrl);

        // Short-query prefix path.
        var (prefix, _) = await _songs.GetPagedAsync(1, 20, "Zz", CancellationToken.None);
        Assert.Equal(ArtistPictureUrl, prefix.Single().ImageUrl);
    }

    // [AC] REQ-ART-19: catalog rows show the song image, else the artist image of the song's original artist
    [Fact]
    public async Task GetPagedByArtistAsync_RowImage_SongImageElseOriginalArtistImage()
    {
        var original = await SeedArtistAsync("Original Artist", ArtistPictureUrl);
        var performer = await SeedArtistAsync("Performer", null);
        var withCover = await SeedSongAsync(original.Id, "Catalog Song", CoverUrl);
        var withoutCover = await SeedSongAsync(original.Id, "Catalog Song B", null);
        _db.Catalog.Add(new Catalog { ArtistId = performer.Id, SongId = withCover.Id });
        _db.Catalog.Add(new Catalog { ArtistId = performer.Id, SongId = withoutCover.Id });
        await _db.SaveChangesAsync();

        var (items, _) = await _catalog.GetPagedByArtistAsync(
            performer.Id, 1, 20, null, CancellationToken.None);

        var imageByTitle = items.ToDictionary(i => i.Title, i => i.ImageUrl);
        Assert.Equal(CoverUrl, imageByTitle["Catalog Song"]);
        Assert.Equal(ArtistPictureUrl, imageByTitle["Catalog Song B"]);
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

    private async Task<Song> SeedSongAsync(int artistId, string title, string? imageUrl)
    {
        var song = new Song
        {
            ArtistId = artistId,
            Title = title,
            ImageUrl = imageUrl,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Songs.Add(song);
        await _db.SaveChangesAsync();
        return song;
    }
}
