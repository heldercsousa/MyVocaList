using Microsoft.EntityFrameworkCore;
using MyVocaList.Infra;
using MyVocaList.Infra.Repository;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Repositories;

/// <summary>
/// Integration tests for Song resolution query methods (Wave 2).
/// Uses real SQLite + CollationInterceptor to validate collation behaviour.
/// </summary>
public class SongRepositoryResolutionTests : IAsyncLifetime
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

    // ── ExistsByTitleForArtistAsync — identity (artist, title), accent + case insensitive ────

    // [AC] REQ-RMV-06: identity match ignores accent and case; excludeId skips the edited song; another artist never matches
    [Fact]
    public async Task ExistsByTitleForArtistAsync_IdentityRules_MatchAccentCaseExcludeIdAndArtist()
    {
        var artist = await SeedArtistAsync("Artista");
        var other = await SeedArtistAsync("Artist Two");
        _db.Songs.Add(MakeSong(artist.Id, "Café"));
        var song = MakeSong(artist.Id, "Song Title");
        _db.Songs.Add(song);
        _db.Songs.Add(MakeSong(artist.Id, "Shared Title"));
        await _db.SaveChangesAsync();

        Assert.True(await _repo.ExistsByTitleForArtistAsync(artist.Id, "cafe", CancellationToken.None));
        Assert.False(await _repo.ExistsByTitleForArtistAsync(artist.Id, "song title", song.Id, CancellationToken.None));
        Assert.False(await _repo.ExistsByTitleForArtistAsync(other.Id, "shared title", CancellationToken.None));
    }

    // [AC] INV-RMV-1 / REQ-RMV-02: the 2-column unique index (ArtistId, Title) rejects a duplicate identity incl. accent/case variants
    [Fact]
    public async Task DuplicateTitleForArtist_ThrowsDbUpdateException()
    {
        var artist = await SeedArtistAsync("The Who");
        _db.Songs.Add(MakeSong(artist.Id, "My Generation"));
        await _db.SaveChangesAsync();

        _db.Songs.Add(MakeSong(artist.Id, "my generation"));

        await Assert.ThrowsAsync<DbUpdateException>(() => _db.SaveChangesAsync());
    }

    // ── Helpers ───────────────────────────────────────────────────────────
    // BUG-085: the prefix-pool candidate tests that lived here were retired and
    // rewritten as SongRepositoryArtistTrigramTests (SearchTitleCandidatesForArtistAsync, REQ-SFT-23).
    // They moved there because that class uses MigrateAsync (SongSearch FTS index present).

    private async Task<Artist> SeedArtistAsync(string name)
    {
        var artist = new Artist
        {
            Name = name,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Artists.Add(artist);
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
}
