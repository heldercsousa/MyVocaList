using Microsoft.EntityFrameworkCore;
using MyVocaList.Infra;
using MyVocaList.Infra.Repository;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Repositories;

public class CatalogRepositoryTests : IAsyncLifetime
{
    private AppDbContext _db;
    private CatalogRepository _repo;

    public async Task InitializeAsync()
    {
        _db = TestDbContextFactory.Create();
        await _db.Database.EnsureCreatedAsync();
        _repo = new CatalogRepository(_db);
    }

    public async Task DisposeAsync()
    {
        await _db.DeleteTestDatabaseAsync();
        await _db.DisposeAsync();
    }

    // ── ExistsAsync ───────────────────────────────────────────────────────

    // ── AddAsync ──────────────────────────────────────────────────────────

    [Fact]
    public async Task AddAsync_DuplicateEntry_ThrowsDbUpdateException()
    {
        var originalArtist = await SeedArtistAsync("Original Artist");
        var performer = await SeedArtistAsync("Performer");
        var song = await SeedSongAsync(originalArtist.Id, "Unique Song");

        await _repo.AddAsync(new Catalog { ArtistId = performer.Id, SongId = song.Id }, CancellationToken.None);
        await _db.SaveChangesAsync();

        // Detach tracked entities so EF doesn't raise identity conflict before hitting the DB constraint
        _db.ChangeTracker.Clear();

        await _repo.AddAsync(new Catalog { ArtistId = performer.Id, SongId = song.Id }, CancellationToken.None);

        await Assert.ThrowsAsync<DbUpdateException>(() => _db.SaveChangesAsync());
    }

    // ── RemoveAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task RemoveAsync_ExistingEntry_ExistsReturnsFalse()
    {
        var originalArtist = await SeedArtistAsync("Original Artist");
        var performer = await SeedArtistAsync("Performer");
        var song = await SeedSongAsync(originalArtist.Id, "Removable Song");

        await _repo.AddAsync(new Catalog { ArtistId = performer.Id, SongId = song.Id }, CancellationToken.None);
        await _db.SaveChangesAsync();

        await _repo.RemoveAsync(performer.Id, song.Id, CancellationToken.None);

        var exists = await _repo.ExistsAsync(performer.Id, song.Id, CancellationToken.None);

        Assert.False(exists);
    }

    // ── CountByArtistAsync ────────────────────────────────────────────────

    // ── GetPagedByArtistAsync ─────────────────────────────────────────────

    [Fact]
    public async Task GetPagedByArtistAsync_FiltersToArtistAndByTitleQuery()
    {
        var originalArtist = await SeedArtistAsync("Original Artist");
        var artist1 = await SeedArtistAsync("Artist One");
        var artist2 = await SeedArtistAsync("Artist Two");
        var performer = await SeedArtistAsync("Metallica");
        var song1 = await SeedSongAsync(originalArtist.Id, "Song For A1");
        var song2 = await SeedSongAsync(originalArtist.Id, "Song For A2");
        var song3 = await SeedSongAsync(originalArtist.Id, "Enter Sandman");
        var song4 = await SeedSongAsync(originalArtist.Id, "Nothing Else Matters");

        await _repo.AddAsync(new Catalog { ArtistId = artist1.Id, SongId = song1.Id }, CancellationToken.None);
        await _repo.AddAsync(new Catalog { ArtistId = artist2.Id, SongId = song2.Id }, CancellationToken.None);
        await _repo.AddAsync(new Catalog { ArtistId = performer.Id, SongId = song3.Id }, CancellationToken.None);
        await _repo.AddAsync(new Catalog { ArtistId = performer.Id, SongId = song4.Id }, CancellationToken.None);
        await _db.SaveChangesAsync();

        var (items, totalCount) = await _repo.GetPagedByArtistAsync(
            artist1.Id, 1, 20, null, CancellationToken.None);

        Assert.Equal(1, totalCount);
        Assert.Equal("Song For A1", items.Single().Title);

        // A title query narrows the performer's catalog to one match
        var (matches, matchCount) = await _repo.GetPagedByArtistAsync(
            performer.Id, 1, 20, "enter", CancellationToken.None);

        Assert.Equal(1, matchCount);
        Assert.Equal("Enter Sandman", matches.Single().Title);
    }

    // ── IsDerivedAsync / RemoveCoversAsync (CATALOG-PROP) ─────────────────

    private async Task AddCatalogAsync(int artistId, int songId)
    {
        await _repo.AddAsync(new Catalog { ArtistId = artistId, SongId = songId }, CancellationToken.None);
        await _db.SaveChangesAsync();
    }

    [Fact]
    // [AC] REQ-CATPROP-06: an author row is derived, a cover row is not, and a missing row is not
    public async Task IsDerivedAsync_AuthorCoverAndMissingRows_ClassifiedCorrectly()
    {
        var a = await SeedArtistAsync("A");
        var b = await SeedArtistAsync("B");
        var own = await SeedSongAsync(a.Id, "Own");
        var cover = await SeedSongAsync(b.Id, "Cover");
        var missing = await SeedSongAsync(b.Id, "Missing");
        await AddCatalogAsync(a.Id, own.Id);
        await AddCatalogAsync(a.Id, cover.Id);

        Assert.True(await _repo.IsDerivedAsync(a.Id, own.Id, CancellationToken.None));
        Assert.False(await _repo.IsDerivedAsync(a.Id, cover.Id, CancellationToken.None));
        Assert.False(await _repo.IsDerivedAsync(a.Id, missing.Id, CancellationToken.None));
    }

    [Fact]
    // [AC] REQ-CATPROP-07: bulk remove removes covers only, counts each id once, ignores unknown ids, and leaves other artists' covers of the same song
    public async Task RemoveCoversAsync_MixedUnknownDuplicateAndSharedCover_RemovesCoversOnly()
    {
        var a = await SeedArtistAsync("A");
        var b = await SeedArtistAsync("B");
        var c = await SeedArtistAsync("C");
        var own = await SeedSongAsync(a.Id, "Own");
        var cover = await SeedSongAsync(b.Id, "Cover");
        var duplicated = await SeedSongAsync(b.Id, "Duplicated");
        var shared = await SeedSongAsync(b.Id, "Shared");
        await AddCatalogAsync(a.Id, own.Id);
        await AddCatalogAsync(a.Id, cover.Id);
        await AddCatalogAsync(a.Id, duplicated.Id);
        await AddCatalogAsync(a.Id, shared.Id);
        await AddCatalogAsync(c.Id, shared.Id);

        // Derived row is kept, cover row is removed, unknown id counts in neither total
        var mixed = await _repo.RemoveCoversAsync(a.Id, [own.Id, cover.Id, 999], CancellationToken.None);
        Assert.Equal((1, 1), mixed);
        Assert.True(await _repo.ExistsAsync(a.Id, own.Id, CancellationToken.None));
        Assert.False(await _repo.ExistsAsync(a.Id, cover.Id, CancellationToken.None));

        // Unknown id alone counts in neither total
        var unknownOnly = await _repo.RemoveCoversAsync(a.Id, [999], CancellationToken.None);
        Assert.Equal((0, 0), unknownOnly);

        // Duplicated id is counted once and does not throw
        var duplicate = await _repo.RemoveCoversAsync(a.Id, [duplicated.Id, duplicated.Id], CancellationToken.None);
        Assert.Equal((1, 0), duplicate);

        // Another artist's cover of the same song survives
        await _repo.RemoveCoversAsync(a.Id, [shared.Id], CancellationToken.None);
        Assert.True(await _repo.ExistsAsync(c.Id, shared.Id, CancellationToken.None));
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

    private async Task<Song> SeedSongAsync(int artistId, string title)
    {
        var song = new Song
        {
            ArtistId = artistId,
            Title = title,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Set<Song>().Add(song);
        await _db.SaveChangesAsync();
        return song;
    }
}
