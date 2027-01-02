using Microsoft.EntityFrameworkCore;
using MyVocaList.Domain.Entity;
using MyVocaList.Infra;
using MyVocaList.Infra.Repository;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Repositories;

/// <summary>
/// Task 3.9b: FTS5 trigram artist-name candidate search.
/// Real SQLite temp file, schema built with MigrateAsync so the ArtistSearch index and triggers exist.
/// </summary>
public class ArtistRepositorySearchTests : IAsyncLifetime
{
    private AppDbContext _db;
    private ArtistRepository _repo;

    public async Task InitializeAsync()
    {
        _db = TestDbContextFactory.Create();
        await _db.Database.MigrateAsync();
        _repo = new ArtistRepository(_db);

        foreach (var name in new[] { "Metallica", "The Beatles", "Beyoncé", "U2", "Oasis" })
            _db.Artists.Add(MakeArtist(name));
        await _db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await _db.DeleteTestDatabaseAsync();
        await _db.DisposeAsync();
    }

    private static Artist MakeArtist(string name)
        => new() { Name = name, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };

    // [AC] REQ-SFT-19: a typo, case or article change, diacritics and names under 3 chars still retrieve the artist
    [Theory]
    [InlineData("Metalica", "Metallica")]
    [InlineData("beatles", "The Beatles")]
    [InlineData("beyonce", "Beyoncé")]
    [InlineData("u2", "U2")]
    public async Task SearchNameCandidatesAsync_VariantQuery_RetrievesArtist(string query, string expectedName)
    {
        var hits = await _repo.SearchNameCandidatesAsync(query, 50, CancellationToken.None);
        Assert.Contains(hits, a => a.Name == expectedName);
    }

    // [AC] REQ-SFT-19: FTS syntax characters in the query never throw
    [Theory]
    [InlineData("\"")]
    [InlineData("a\"b")]
    [InlineData("metal*")]
    [InlineData("(meta")]
    [InlineData("NEAR metal")]
    [InlineData("metal AND")]
    [InlineData("-metal")]
    public async Task SearchNameCandidatesAsync_FtsSyntaxCharacters_DoNotThrow(string query)
    {
        var hits = await _repo.SearchNameCandidatesAsync(query, 50, CancellationToken.None);
        Assert.NotNull(hits);
    }
}
