using Microsoft.EntityFrameworkCore;
using MyVocaList.Domain.Entity;
using MyVocaList.Infra;
using MyVocaList.Infra.Repository;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Repositories;

/// <summary>
/// REQ-SLD-01 to 04: the Songs list search (SongRepository.GetPagedAsync) over title and artist.
/// Real SQLite temp file, schema built with MigrateAsync so the SongSearch index and triggers exist.
/// </summary>
public class SongRepositoryListSearchTests : IAsyncLifetime
{
    private AppDbContext _db;
    private SongRepository _repo;

    public async Task InitializeAsync()
    {
        _db = TestDbContextFactory.Create();
        await _db.Database.MigrateAsync();
        _repo = new SongRepository(_db);
    }

    public async Task DisposeAsync()
    {
        await _db.DeleteTestDatabaseAsync();
        await _db.DisposeAsync();
    }

    // [AC] REQ-SLD-01: a query with a word of 3+ characters finds songs through their artist name
    [Fact]
    public async Task GetPagedAsync_QueryMatchesArtistName_ReturnsThatArtistsSongs()
    {
        var guns = await SeedArtistAsync(_db, "Guns N' Roses");
        var cyndi = await SeedArtistAsync(_db, "Cyndi Lauper");
        await SeedSongAsync(_db, guns.Id, "Don't Cry");
        await SeedSongAsync(_db, guns.Id, "Sweet Child O' Mine");
        await SeedSongAsync(_db, cyndi.Id, "Time After Time");

        var (items, _) = await _repo.GetPagedAsync(1, 20, "guns", CancellationToken.None);

        var titles = items.Select(i => i.Title).ToList();
        Assert.Contains("Don't Cry", titles);
        Assert.Contains("Sweet Child O' Mine", titles);
        Assert.DoesNotContain("Time After Time", titles);
    }

    // [AC] REQ-SLD-01: without the search index the list falls back to the title prefix and does not throw
    [Fact]
    public async Task GetPagedAsync_IndexTableMissing_FallsBackToTitlePrefix()
    {
        await using var plain = TestDbContextFactory.Create();
        await plain.Database.EnsureCreatedAsync();
        try
        {
            var abba = await SeedArtistAsync(plain, "ABBA");
            await SeedSongAsync(plain, abba.Id, "Abba Song");
            var repo = new SongRepository(plain);

            var (items, totalCount) = await repo.GetPagedAsync(1, 20, "abba", CancellationToken.None);

            Assert.Contains(items, i => i.Title == "Abba Song");
            Assert.Equal(1, totalCount);
        }
        finally
        {
            await plain.DeleteTestDatabaseAsync();
        }
    }

    // [AC] REQ-SLD-02: a title hit ranks before artist-only hits, and equal rank and length fall back to id order
    [Fact]
    public async Task GetPagedAsync_FullTextQuery_OrdersByRankThenTitleLengthThenId()
    {
        var artistA = await SeedArtistAsync(_db, "Artist A");
        var artistB = await SeedArtistAsync(_db, "Artist B");
        var crystal = await SeedArtistAsync(_db, "Crystal Band");
        var cryA = await SeedSongAsync(_db, artistA.Id, "Cry");
        var cryB = await SeedSongAsync(_db, artistB.Id, "Cry");
        var artistOnly = await SeedSongAsync(_db, crystal.Id, "Sweet Song");

        var (items, _) = await _repo.GetPagedAsync(1, 20, "cry", CancellationToken.None);

        Assert.Equal(new[] { cryA.Id, cryB.Id, artistOnly.Id }, items.Select(i => i.Id).ToArray());
    }

    // [AC] REQ-SLD-35: a short query finds songs through the artist name or a title that contains it, ignoring letter case and accents
    [Fact]
    public async Task GetPagedAsync_ShortQuery_MatchesArtistOrTitleCaseAndAccentFolded()
    {
        var abba = await SeedArtistAsync(_db, "ABBA");
        var beatles = await SeedArtistAsync(_db, "Beatles");
        var u2 = await SeedArtistAsync(_db, "U2");
        var quartet = await SeedArtistAsync(_db, "Quartet");
        await SeedSongAsync(_db, abba.Id, "Abba Song");
        await SeedSongAsync(_db, abba.Id, "Dancing Queen");
        await SeedSongAsync(_db, beatles.Id, "Yesterday");
        await SeedSongAsync(_db, u2.Id, "One");
        await SeedSongAsync(_db, quartet.Id, "Été");

        // The artist name matches both ABBA songs.
        var (byArtist, _) = await _repo.GetPagedAsync(1, 20, "ab", CancellationToken.None);
        Assert.Equal(new[] { "Abba Song", "Dancing Queen" }, byArtist.Select(i => i.Title).OrderBy(t => t, StringComparer.Ordinal).ToArray());

        // "Yesterday" matches by its title; "Beatles" also contains "es", and the song is still returned once.
        var (byTitle, _) = await _repo.GetPagedAsync(1, 20, "es", CancellationToken.None);
        Assert.Equal(new[] { "Yesterday" }, byTitle.Select(i => i.Title).ToArray());

        // The artist name contains the text.
        var (byArtistName, _) = await _repo.GetPagedAsync(1, 20, "u2", CancellationToken.None);
        Assert.Equal(new[] { "One" }, byArtistName.Select(i => i.Title).ToArray());

        // "TÉ" is inside "Été", not at its start: the match needs the contains rule and folded case and accents.
        var (byFolded, _) = await _repo.GetPagedAsync(1, 20, "TÉ", CancellationToken.None);
        var foldedTitles = byFolded.Select(i => i.Title).ToList();
        Assert.Contains("Été", foldedTitles);
        Assert.DoesNotContain("One", foldedTitles);
        Assert.DoesNotContain("Abba Song", foldedTitles);
    }

    // [AC] REQ-SLD-02: a short query lists title-prefix matches first, then by title
    [Fact]
    public async Task GetPagedAsync_ShortQuery_PrefixFirstThenTitleOrder()
    {
        var abba = await SeedArtistAsync(_db, "ABBA");
        var quartet = await SeedArtistAsync(_db, "Quartet");
        await SeedSongAsync(_db, abba.Id, "Abba Song");
        await SeedSongAsync(_db, abba.Id, "Abacus");
        await SeedSongAsync(_db, quartet.Id, "Bleed");
        await SeedSongAsync(_db, quartet.Id, "Let It Be");
        await SeedSongAsync(_db, quartet.Id, "Zebra Crossing");

        var (byAb, _) = await _repo.GetPagedAsync(1, 20, "ab", CancellationToken.None);
        Assert.Equal(new[] { "Abacus", "Abba Song" }, byAb.Select(i => i.Title).ToArray());

        var (byLe, _) = await _repo.GetPagedAsync(1, 20, "le", CancellationToken.None);
        Assert.Equal(new[] { "Let It Be", "Bleed" }, byLe.Select(i => i.Title).ToArray());
    }

    // [AC] REQ-SLD-03: pages of a short-text search and of a full-text search are disjoint and together reach every match
    [Fact]
    public async Task GetPagedAsync_PagedSearches_AreDisjointAndCoverEveryMatch()
    {
        var quartet = await SeedArtistAsync(_db, "Quartet");
        var choir = await SeedArtistAsync(_db, "Hymn Choir");
        for (var i = 1; i <= 45; i++)
        {
            await SeedSongAsync(_db, quartet.Id, $"Cab {i:D2}");
            await SeedSongAsync(_db, choir.Id, $"Hymn {i:D2} Cry");
        }

        await CollectAllPagesAsync("ab");
        await CollectAllPagesAsync("cry");
    }

    private async Task<List<int>> CollectAllPagesAsync(string query)
    {
        var ids = new List<int>();
        for (var page = 1; page <= 3; page++)
        {
            var (items, totalCount) = await _repo.GetPagedAsync(page, 20, query, CancellationToken.None);
            Assert.Equal(45, totalCount);
            ids.AddRange(items.Select(i => i.Id));
        }

        Assert.Equal(45, ids.Count);
        Assert.Equal(45, ids.Distinct().Count());
        return ids;
    }

    private static async Task<Artist> SeedArtistAsync(AppDbContext db, string name, string? imageUrl = null)
    {
        var artist = new Artist
        {
            Name = name,
            ImageUrl = imageUrl,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.Artists.Add(artist);
        await db.SaveChangesAsync();
        return artist;
    }

    private static async Task<Song> SeedSongAsync(AppDbContext db, int artistId, string title)
    {
        var song = new Song
        {
            ArtistId = artistId,
            Title = title,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.Songs.Add(song);
        await db.SaveChangesAsync();
        return song;
    }
}
