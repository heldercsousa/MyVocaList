using Microsoft.EntityFrameworkCore;
using MyVocaList.Contracts.Enums;
using MyVocaList.Infra;
using MyVocaList.Infra.Repository;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Repositories;

public class SongRepositoryTests : IAsyncLifetime
{
    private AppDbContext _db;
    private SongRepository _repo;

    public async Task InitializeAsync()
    {
        _db = TestDbContextFactory.Create();
        await _db.Database.EnsureCreatedAsync();
        _repo = new SongRepository(_db);
    }

    public async Task DisposeAsync()
    {
        await _db.DeleteTestDatabaseAsync();
        await _db.DisposeAsync();
    }

    // ── GetPagedAsync ─────────────────────────────────────────────────────

    [Fact]
    public async Task GetPagedAsync_NoQuery_ReturnsSongsSortedByTitle()
    {
        var artist = await SeedArtistAsync("The Beatles");
        _db.Set<Song>().AddRange(
            MakeSong(artist.Id, "Yesterday"),
            MakeSong(artist.Id, "Come Together"),
            MakeSong(artist.Id, "Hey Jude"));
        await _db.SaveChangesAsync();

        var (items, totalCount) = await _repo.GetPagedAsync(
            1, 20, null, CancellationToken.None);

        Assert.Equal(3, totalCount);
        var titles = items.Select(s => s.Title).ToList();
        Assert.Equal("Come Together", titles[0]);
        Assert.Equal("Hey Jude", titles[1]);
        Assert.Equal("Yesterday", titles[2]);
    }

    [Fact]
    public async Task GetPagedAsync_Page2_SkipsFirstPage()
    {
        var artist = await SeedArtistAsync("Pink Floyd");
        _db.Set<Song>().AddRange(
            MakeSong(artist.Id, "Comfortably Numb"),
            MakeSong(artist.Id, "Money"),
            MakeSong(artist.Id, "Wish You Were Here"));
        await _db.SaveChangesAsync();

        var (items, totalCount) = await _repo.GetPagedAsync(
            2, 2, null, CancellationToken.None);

        Assert.Equal(3, totalCount);
        Assert.Single(items);
        Assert.Equal("Wish You Were Here", items.Single().Title);
    }

    // ── ExistsByTitleForArtistAsync ───────────────────────────────────────

    // ── Composite unique constraint ───────────────────────────────────────

    // ── GetByExternalIdAsync ──────────────────────────────────────────────

    [Fact]
    public async Task GetByExternalIdAsync_ExistingExternalId_ReturnsSong()
    {
        var artist = await SeedArtistAsync("The Doors");
        var song = MakeSong(artist.Id, "Light My Fire");
        song.ExternalId = "mb-song-99999";
        song.ExternalProvider = "musicbrainz";
        _db.Set<Song>().Add(song);
        await _db.SaveChangesAsync();

        var found = await _repo.GetByExternalIdAsync("mb-song-99999", "musicbrainz", CancellationToken.None);

        Assert.NotNull(found);
        Assert.Equal("Light My Fire", found.Title);
    }

    // [AC] REQ-SLD-22: a saved lyrics origin reads back equal, and the column stores the enum name
    [Theory]
    [InlineData(LyricsOrigin.LyricsSource)]
    [InlineData(LyricsOrigin.User)]
    [InlineData(LyricsOrigin.NoneFound)]
    public async Task LyricsOrigin_EachValueRoundTrips(LyricsOrigin origin)
    {
        var artist = await SeedArtistAsync("Metallica");
        var song = MakeSong(artist.Id, "One");
        song.LyricsOrigin = origin;
        _db.Set<Song>().Add(song);
        await _db.SaveChangesAsync();

        var rawText = await _db.Database.SqlQueryRaw<string>("SELECT LyricsOrigin AS Value FROM Songs").SingleAsync();
        _db.ChangeTracker.Clear();
        var stored = await _repo.GetByIdAsync(song.Id, CancellationToken.None);

        Assert.Equal(origin.ToString(), rawText);
        Assert.Equal(origin, stored!.LyricsOrigin);
    }

    // ── DeleteAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_MultipleSongs_AllRemoved()
    {
        var artist = await SeedArtistAsync("Artist");
        var song1 = MakeSong(artist.Id, "First Song");
        var song2 = MakeSong(artist.Id, "Second Song");
        _db.Set<Song>().AddRange(song1, song2);
        await _db.SaveChangesAsync();

        await _repo.DeleteAsync([song1.Id, song2.Id], CancellationToken.None);
        await _db.SaveChangesAsync();

        var remaining = await _db.Set<Song>().CountAsync(s => s.ArtistId == artist.Id);
        Assert.Equal(0, remaining);
    }

    [Fact]
    // [AC] REQ-CATPROP-05: deleting a song removes all its catalog rows (existing DB cascade)
    public async Task DeleteAsync_Song_RemovesDerivedAndCoverCatalogRows()
    {
        var author = await SeedArtistAsync("Author");
        var coverer = await SeedArtistAsync("Coverer");
        var song = MakeSong(author.Id, "Doomed");
        var other = MakeSong(author.Id, "Survivor");
        _db.Set<Song>().AddRange(song, other);
        await _db.SaveChangesAsync();
        _db.Set<Catalog>().AddRange(
            new Catalog { ArtistId = author.Id, SongId = song.Id },
            new Catalog { ArtistId = coverer.Id, SongId = song.Id },
            new Catalog { ArtistId = author.Id, SongId = other.Id });
        await _db.SaveChangesAsync();

        await _repo.DeleteAsync([song.Id], CancellationToken.None);
        await _db.SaveChangesAsync();

        Assert.Equal(0, await _db.Set<Catalog>().CountAsync(c => c.SongId == song.Id));
        Assert.True(await _db.Set<Catalog>().AnyAsync(c => c.ArtistId == author.Id && c.SongId == other.Id));
        Assert.Null(await _repo.GetByIdAsync(song.Id, CancellationToken.None));
    }

    // ── CountByArtistAsync ────────────────────────────────────────────────

    [Fact]
    // [AC] REQ-CATPROP-10: only owned songs are counted, covers are not
    public async Task CountByArtistAsync_ReturnsOwnedSongsOnly()
    {
        var a = await SeedArtistAsync("A");
        var b = await SeedArtistAsync("B");
        var s1 = MakeSong(a.Id, "One");
        var s2 = MakeSong(a.Id, "Two");
        var cover = MakeSong(b.Id, "Theirs");
        _db.Set<Song>().AddRange(s1, s2, cover);
        await _db.SaveChangesAsync();
        _db.Set<Catalog>().Add(new Catalog { ArtistId = a.Id, SongId = cover.Id });
        await _db.SaveChangesAsync();

        Assert.Equal(2, await _repo.CountByArtistAsync(a.Id, CancellationToken.None));
        Assert.Equal(0, await _repo.CountByArtistAsync(9999, CancellationToken.None));
    }

    // ── Lyrics field ─────────────────────────────────────────────────────

    // ── Catalog join table ────────────────────────────────────────────────

    [Fact]
    public async Task AddAsync_CatalogEntry_LinksArtistAndSong()
    {
        var originalArtist = await SeedArtistAsync("Original Artist");
        var performer = await SeedArtistAsync("Performer Artist");
        var song = MakeSong(originalArtist.Id, "Cover Song");
        _db.Set<Song>().Add(song);
        await _db.SaveChangesAsync();

        _db.Catalog.Add(new Catalog { ArtistId = performer.Id, SongId = song.Id });
        await _db.SaveChangesAsync();

        var exists = await _db.Catalog.AnyAsync(c => c.ArtistId == performer.Id && c.SongId == song.Id);

        Assert.True(exists);
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private async Task<Artist> SeedArtistAsync(string name)
    {
        var artist = new Artist
        {
            Name = name,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Set<Artist>().Add(artist);
        await _db.SaveChangesAsync();
        return artist;
    }

    private static Song MakeSong(int artistId, string title) => new()
    {
        ArtistId = artistId,
        Title = title,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    // ── Accent-insensitive search ─────────────────────────────────────────

    // ── GetByTitlesCollatedAsync ─────────────────────────────────────────

    // ── Lookups (SFT) ──────────────────────────────────────────────────────

    [Fact]
    // [AC] REQ-SFT-42: collated (artist, title) match ignores accent difference
    public async Task FindIdByTitleForArtistAsync_AccentOnlyDifference_ReturnsStoredId()
    {
        var artist = await SeedArtistAsync("Ana Carolina");
        var song = MakeSong(artist.Id, "Não Sei");
        _db.Set<Song>().Add(song);
        await _db.SaveChangesAsync();

        var found = await _repo.FindIdByTitleForArtistAsync(
            artist.Id, "Nao Sei", null, CancellationToken.None);

        Assert.Equal(song.Id, found);
    }

    [Fact]
    // [AC] REQ-RMV-06: case-only difference is an identity match (collation, not Version)
    public async Task FindIdByTitleForArtistAsync_CaseOnlyDifference_ReturnsStoredId()
    {
        var artist = await SeedArtistAsync("Radiohead");
        var song = MakeSong(artist.Id, "Creep");
        _db.Set<Song>().Add(song);
        await _db.SaveChangesAsync();

        var found = await _repo.FindIdByTitleForArtistAsync(
            artist.Id, "creep", null, CancellationToken.None);

        Assert.Equal(song.Id, found);
    }

    [Fact]
    // [AC] REQ-RMV-06: excluding the only matching row (the song being edited) yields no match
    public async Task FindIdByTitleForArtistAsync_ExcludeSelf_ReturnsNull()
    {
        var artist = await SeedArtistAsync("The Who");
        var song = MakeSong(artist.Id, "My Generation");
        _db.Set<Song>().Add(song);
        await _db.SaveChangesAsync();

        var found = await _repo.FindIdByTitleForArtistAsync(
            artist.Id, "My Generation", song.Id, CancellationToken.None);

        Assert.Null(found);
    }

    [Fact]
    // [AC] REQ-SFT-26: another song already holds this external identity
    public async Task ExistsByExternalIdentityAsync_HeldByAnotherSong_ReturnsTrue()
    {
        var artist = await SeedArtistAsync("Deezer Artist");
        var song = MakeSong(artist.Id, "Deezer Song");
        song.ExternalProvider = "Deezer";
        song.ExternalId = "3135556";
        _db.Set<Song>().Add(song);
        await _db.SaveChangesAsync();

        var result = await _repo.ExistsByExternalIdentityAsync(
            "Deezer", "3135556", null, CancellationToken.None);

        Assert.True(result);
    }

    [Fact]
    // [AC] REQ-SFT-26: excluding the holder itself means the identity is not held by another song
    public async Task ExistsByExternalIdentityAsync_HeldOnlyBySelf_ReturnsFalse()
    {
        var artist = await SeedArtistAsync("Deezer Artist");
        var song = MakeSong(artist.Id, "Deezer Song");
        song.ExternalProvider = "Deezer";
        song.ExternalId = "3135556";
        _db.Set<Song>().Add(song);
        await _db.SaveChangesAsync();

        var result = await _repo.ExistsByExternalIdentityAsync(
            "Deezer", "3135556", song.Id, CancellationToken.None);

        Assert.False(result);
    }

    [Fact]
    // [AC] REQ-SFT-26: an unknown external identity is not held by any song
    public async Task ExistsByExternalIdentityAsync_Unknown_ReturnsFalse()
    {
        var result = await _repo.ExistsByExternalIdentityAsync(
            "Deezer", "unknown-id", null, CancellationToken.None);

        Assert.False(result);
    }
}
