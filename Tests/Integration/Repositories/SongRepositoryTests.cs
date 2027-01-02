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

    // [AC] REQ-SLD-02: the unfiltered list is sorted by title, and page 2 skips the first page
    [Fact]
    public async Task GetPagedAsync_Unfiltered_SortsByTitleAndPage2SkipsFirstPage()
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

        var (page2, _) = await _repo.GetPagedAsync(2, 2, null, CancellationToken.None);
        Assert.Single(page2);
        Assert.Equal("Yesterday", page2.Single().Title);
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
        _db.Set<SongKaraokeUrl>().Add(new SongKaraokeUrl { SongId = song.Id, VideoId = "dQw4w9WgXcQ", AddedAt = DateTime.UtcNow });
        await _db.SaveChangesAsync();

        await _repo.DeleteAsync([song.Id], CancellationToken.None);
        await _db.SaveChangesAsync();

        Assert.Equal(0, await _db.Set<Catalog>().CountAsync(c => c.SongId == song.Id));
        Assert.True(await _db.Set<Catalog>().AnyAsync(c => c.ArtistId == author.Id && c.SongId == other.Id));
        Assert.Equal(0, await _db.Set<SongKaraokeUrl>().CountAsync(k => k.SongId == song.Id));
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
    // [AC] REQ-SFT-42, REQ-RMV-06: collated (artist, title) match ignores accent and case; excluding the edited song yields no match
    public async Task FindIdByTitleForArtistAsync_CollationAndExcludeSelf_ReturnsExpectedId()
    {
        var ana = await SeedArtistAsync("Ana Carolina");
        var radiohead = await SeedArtistAsync("Radiohead");
        var who = await SeedArtistAsync("The Who");
        var accented = MakeSong(ana.Id, "Não Sei");
        var creep = MakeSong(radiohead.Id, "Creep");
        var generation = MakeSong(who.Id, "My Generation");
        _db.Set<Song>().AddRange(accented, creep, generation);
        await _db.SaveChangesAsync();

        Assert.Equal(accented.Id, await _repo.FindIdByTitleForArtistAsync(ana.Id, "Nao Sei", null, CancellationToken.None));
        Assert.Equal(creep.Id, await _repo.FindIdByTitleForArtistAsync(radiohead.Id, "creep", null, CancellationToken.None));
        Assert.Null(await _repo.FindIdByTitleForArtistAsync(who.Id, "My Generation", generation.Id, CancellationToken.None));
    }

    [Fact]
    // [AC] REQ-SFT-26: a held identity counts for another song only; the holder itself and unknown identities do not
    public async Task ExistsByExternalIdentityAsync_HeldByAnotherOnly_ReturnsTrueOnlyForOthers()
    {
        var artist = await SeedArtistAsync("Deezer Artist");
        var song = MakeSong(artist.Id, "Deezer Song");
        song.ExternalProvider = "Deezer";
        song.ExternalId = "3135556";
        _db.Set<Song>().Add(song);
        await _db.SaveChangesAsync();

        Assert.True(await _repo.ExistsByExternalIdentityAsync("Deezer", "3135556", null, CancellationToken.None));
        Assert.False(await _repo.ExistsByExternalIdentityAsync("Deezer", "3135556", song.Id, CancellationToken.None));
        Assert.False(await _repo.ExistsByExternalIdentityAsync("Deezer", "unknown-id", null, CancellationToken.None));
    }
}
