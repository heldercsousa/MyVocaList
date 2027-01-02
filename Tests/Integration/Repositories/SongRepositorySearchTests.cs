using Microsoft.EntityFrameworkCore;
using MyVocaList.Domain.Entity;
using MyVocaList.Infra;
using MyVocaList.Infra.Repository;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Repositories;

/// <summary>
/// Task 3.9: FTS5 trigram title/artist candidate search and dedup lookups.
/// Real SQLite temp file, schema built with MigrateAsync so the SongSearch index and triggers exist.
/// </summary>
public class SongRepositorySearchTests : IAsyncLifetime
{
    private AppDbContext _db;
    private SongRepository _repo;

    public async Task InitializeAsync()
    {
        _db = TestDbContextFactory.Create();
        await _db.Database.MigrateAsync();
        _repo = new SongRepository(_db);

        var guns = await SeedArtistAsync("Guns N' Roses");
        var cyndi = await SeedArtistAsync("Cyndi Lauper");
        var cure = await SeedArtistAsync("The Cure");
        var oasis = await SeedArtistAsync("Oasis");
        var ana = await SeedArtistAsync("Ana Carolina");
        var abba = await SeedArtistAsync("ABBA");

        _db.Songs.AddRange(
            MakeSong(guns.Id, "Don't Cry", "Deezer", "3135556"),
            MakeSong(guns.Id, "Don't Cry (Live)"),
            MakeSong(guns.Id, "Sweet Child O' Mine"),
            MakeSong(cyndi.Id, "Cry"),
            MakeSong(cure.Id, "Boys Don't Cry"),
            MakeSong(oasis.Id, "Dont Look Back in Anger"),
            MakeSong(ana.Id, "Não Sei"),
            MakeSong(abba.Id, "Abba Song"));
        await _db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await _db.DeleteTestDatabaseAsync();
        await _db.DisposeAsync();
    }

    // [AC] REQ-SFT-30: query words become an OR of distinct quoted 3-char windows
    // [AC] REQ-SFT-02: a double quote inside a word is doubled inside the quoted window
    [Theory]
    [InlineData("dont cry", "(\"don\" OR \"ont\") AND (\"cry\")")]
    [InlineData("don\"t", "(\"don\" OR \"on\"\"\" OR \"n\"\"t\")")]
    public void BuildTrigramMatch_KnownInput_ReturnsExpectedMatch(string query, string expected)
        => Assert.Equal(expected, FtsQueryBuilder.BuildTrigramMatch(query));

    // [AC] REQ-SFT-33: no word of 3+ chars means no FTS query (prefix path)
    [Theory]
    [InlineData("ab")]
    [InlineData("a b")]
    [InlineData("  ")]
    public void BuildTrigramMatch_NoWordOfThreeChars_ReturnsNull(string query)
        => Assert.Null(FtsQueryBuilder.BuildTrigramMatch(query));

    // [AC] REQ-SFT-30: every query word must match (BUG: shared 3-letter window pulled in unrelated songs)
    [Fact]
    public async Task SearchTitleCandidatesAsync_UnrelatedSharedWindow_NotReturned()
    {
        var hits = await _repo.SearchTitleCandidatesAsync("cry cure", 50, CancellationToken.None);
        Assert.DoesNotContain(hits, h => h.Title == "Cry");
    }

    // [AC] REQ-SFT-30: "dont cry" finds "Don't Cry"
    [Fact]
    public async Task SearchTitleCandidatesAsync_DontCry_IncludesDontCry()
    {
        var hits = await _repo.SearchTitleCandidatesAsync("dont cry", 50, CancellationToken.None);
        Assert.Contains(hits, h => h.Title == "Don't Cry");
    }

    // [AC] REQ-SFT-30: "don cry" finds "Don't Cry"
    [Fact]
    public async Task SearchTitleCandidatesAsync_DonCry_IncludesDontCry()
    {
        var hits = await _repo.SearchTitleCandidatesAsync("don cry", 50, CancellationToken.None);
        Assert.Contains(hits, h => h.Title == "Don't Cry");
    }

    // [AC] REQ-SFT-32: the artist column is searched too
    [Fact]
    public async Task SearchTitleCandidatesAsync_GunsCry_IncludesDontCryViaArtist()
    {
        var hits = await _repo.SearchTitleCandidatesAsync("guns cry", 50, CancellationToken.None);
        Assert.Contains(hits, h => h.Title == "Don't Cry");
    }

    // [AC] REQ-SFT-31: case and diacritics are folded by the tokenizer
    [Theory]
    [InlineData("nao sei")]
    [InlineData("NAO SEI")]
    public async Task SearchTitleCandidatesAsync_NaoSeiAnyCase_MatchesAccentedTitle(string query)
    {
        var hits = await _repo.SearchTitleCandidatesAsync(query, 50, CancellationToken.None);
        Assert.Contains(hits, h => h.Title == "Não Sei");
    }

    // [AC] REQ-SFT-33: queries without a 3-char word use the collated title prefix
    [Theory]
    [InlineData("ab")]
    [InlineData("AB")]
    public async Task SearchTitleCandidatesAsync_ShortQuery_UsesCollatedTitlePrefix(string query)
    {
        var hits = await _repo.SearchTitleCandidatesAsync(query, 50, CancellationToken.None);
        Assert.Contains(hits, h => h.Title == "Abba Song");
    }

    // [AC] REQ-SFT-02: FTS syntax characters never throw
    [Theory]
    [InlineData("\"")]
    [InlineData("don\"t cry")]
    [InlineData("ac/dc")]
    [InlineData("rock*")]
    [InlineData("a:b cry")]
    [InlineData("(cry)")]
    [InlineData("NEAR cry")]
    [InlineData("cry AND")]
    [InlineData("-cry")]
    public async Task SearchTitleCandidatesAsync_FtsSyntaxCharacters_DoNotThrow(string query)
    {
        var hits = await _repo.SearchTitleCandidatesAsync(query, 50, CancellationToken.None);
        Assert.NotNull(hits);
    }

    // [AC] REQ-SFT-05: external-id holders only
    [Fact]
    public async Task FindByExternalIdsAsync_ReturnsHoldersOnly()
    {
        var hits = await _repo.FindByExternalIdsAsync("Deezer", ["3135556", "x"], CancellationToken.None);
        var hit = Assert.Single(hits);
        Assert.Equal("Don't Cry", hit.Title);
        Assert.Equal("3135556", hit.ExternalId);
    }

    // [AC] REQ-RMV-06: the pair match is identity-only; a title with extra text is a different identity and matches its own row only
    [Fact]
    public async Task FindByTitleAndArtistNamesAsync_TitleWithExtraText_MatchesOnlyItsOwnRow()
    {
        var plain = await _repo.FindByTitleAndArtistNamesAsync(
            [("don't cry", "guns n' roses")], CancellationToken.None);
        var withSuffix = await _repo.FindByTitleAndArtistNamesAsync(
            [("don't cry (live)", "guns n' roses")], CancellationToken.None);

        Assert.Equal("Don't Cry", Assert.Single(plain).Title);
        Assert.Equal("Don't Cry (Live)", Assert.Single(withSuffix).Title);
    }

    private async Task<Artist> SeedArtistAsync(string name)
    {
        var artist = new Artist { Name = name, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        _db.Artists.Add(artist);
        await _db.SaveChangesAsync();
        return artist;
    }

    private static Song MakeSong(int artistId, string title,
        string? provider = null, string? externalId = null) => new()
    {
        ArtistId = artistId,
        Title = title,
        ExternalProvider = provider,
        ExternalId = externalId,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };
}
