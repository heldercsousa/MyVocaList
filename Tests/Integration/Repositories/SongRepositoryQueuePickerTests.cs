using Microsoft.EntityFrameworkCore;
using MyVocaList.Domain.Entity;
using MyVocaList.Infra;
using MyVocaList.Infra.Repository;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Repositories;

/// <summary>REQ-QUEUE-34: queue song picker search. Real SQLite temp file.</summary>
public class SongRepositoryQueuePickerTests : IAsyncLifetime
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

    // [AC] REQ-QUEUE-34: the picker finds a song through an artist that performs it in the catalog
    [Fact]
    public async Task SearchForPicker_ArtistMatchesPerformerInCatalog_ReturnsSong()
    {
        var original = NewArtist("Original Band");
        var performer = NewArtist("Cover Performer");
        var other = NewArtist("Someone Else");
        _db.Artists.AddRange(original, performer, other);
        await _db.SaveChangesAsync();
        var covered = NewSong(original.Id, "Covered Song");
        var unrelated = NewSong(other.Id, "Unrelated Song");
        _db.Songs.AddRange(covered, unrelated);
        await _db.SaveChangesAsync();
        _db.Catalog.Add(new Catalog { ArtistId = performer.Id, SongId = covered.Id });
        await _db.SaveChangesAsync();

        var hits = await _repo.SearchForPickerAsync("Performer", 20, CancellationToken.None);

        var hit = Assert.Single(hits);
        Assert.Equal(covered.Id, hit.Id);
    }

    private static Artist NewArtist(string name) =>
        new() { Name = name, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };

    private static Song NewSong(int artistId, string title) =>
        new() { ArtistId = artistId, Title = title, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
}
