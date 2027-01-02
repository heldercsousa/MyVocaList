using MyVocaList.Infra;
using MyVocaList.Infra.Repository;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Repositories;

public class VenueRepositoryTests : IAsyncLifetime
{
    private AppDbContext _db = null!;
    private VenueRepository _repo = null!;

    public async Task InitializeAsync()
    {
        _db = TestDbContextFactory.Create();
        await _db.Database.EnsureCreatedAsync();
        _repo = new VenueRepository(_db);
    }

    public async Task DisposeAsync()
    {
        await _db.DeleteTestDatabaseAsync();
        await _db.DisposeAsync();
    }

    // ── AddAsync ──────────────────────────────────────────────────────────────

    // ── GetPagedWithEventInfoAsync ────────────────────────────────────────────

    [Fact]
    public async Task GetPagedWithEventInfoAsync_OrdersByNameAndPage2SkipsFirstPage()
    {
        await _repo.AddAsync(new Venue { Name = "Rock Arena" });
        await _repo.AddAsync(new Venue { Name = "Jazz Club" });
        for (var i = 1; i <= 5; i++)
        {
            await _repo.AddAsync(new Venue { Name = $"Venue {i:D2}" });
        }
        await _db.SaveChangesAsync();

        var (all, total) = await _repo.GetPagedWithEventInfoAsync(1, 20);

        Assert.Equal(7, total);
        var names = all.Select(x => x.venue.Name).ToList();
        Assert.Equal("Jazz Club", names[0]);    // alphabetical order
        Assert.Equal("Rock Arena", names[1]);

        var (page2, _) = await _repo.GetPagedWithEventInfoAsync(pageNumber: 2, pageSize: 2);

        // page 1 of size 2 is Jazz Club and Rock Arena; page 2 starts at Venue 01
        Assert.Equal(new[] { "Venue 01", "Venue 02" }, page2.Select(x => x.venue.Name).ToArray());
    }

    [Fact]
    public async Task GetPagedWithEventInfoAsync_SearchQueries_MatchCaseSubstringAndAccentFolded()
    {
        await _repo.AddAsync(new Venue { Name = "Rock Arena" });
        await _repo.AddAsync(new Venue { Name = "Jazz Club" });
        await _repo.AddAsync(new Venue { Name = "Café do Brasil" });
        await _repo.AddAsync(new Venue { Name = "João's Bar" });
        await _db.SaveChangesAsync();

        // Each query matches exactly one venue.
        await AssertSingleMatchAsync("rock", "Rock Arena");           // word match
        await AssertSingleMatchAsync("JAZZ", "Jazz Club");            // letter case ignored
        await AssertSingleMatchAsync("arena", "Rock Arena");          // substring of a word
        await AssertSingleMatchAsync("cafe", "Café do Brasil");       // accent ignored in the query
        await AssertSingleMatchAsync("JOAO", "João's Bar");           // uppercase and accent ignored
    }

    private async Task AssertSingleMatchAsync(string query, string expectedName)
    {
        var (items, total) = await _repo.GetPagedWithEventInfoAsync(1, 20, query);

        Assert.Equal(1, total);
        Assert.Equal(expectedName, items.First().venue.Name);
    }
}
