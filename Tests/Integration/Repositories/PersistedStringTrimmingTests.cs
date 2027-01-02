using Microsoft.EntityFrameworkCore;
using MyVocaList.Domain.Entity;
using MyVocaList.Infra;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Repositories;

/// <summary>
/// Real-SQLite round-trip tests proving the EF Core <c>ValueConverter</c>s configured per
/// <c>design.md § D3</c> trim/collapse whitespace on write and compose correctly with the
/// existing <c>UseCollation(CollationConstants.Default)</c> comparison behaviour.
/// Uses a real temp-file SQLite database (never the EF in-memory provider) per
/// <c>testing.md</c> anti-pattern rule — collation quirks (<c>EF.Functions.Collate</c>) do not
/// replicate under the in-memory provider.
/// </summary>
public class PersistedStringTrimmingTests : IAsyncLifetime
{
    private AppDbContext _db;

    public async Task InitializeAsync()
    {
        _db = TestDbContextFactory.Create();
        await _db.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _db.DeleteTestDatabaseAsync();
        await _db.DisposeAsync();
    }

    // [AC] REQ-TRIM-05/06: Person.FullName, Person.Email, Artist.Name and Song.Title are edge-trimmed and internally collapsed on save; whitespace-only Email persists as null; trimmed Artist.Name still matches a case-insensitive query.
    [Fact]
    public async Task TextFields_TrimmedAndCollapsedOnSave_AndCaseInsensitiveLookupStillMatches()
    {
        // BUG-088 CHECK: a singer needs an email or a birthday; the whitespace email still persists as null.
        var person = new Person(" John  Doe ") { Email = "john.doe@example.com" };
        var noEmail = new Person("Jane Doe") { Email = "   ", BirthDay = 1, BirthMonth = 1 };
        _db.Set<Person>().AddRange(person, noEmail);

        // Artist.Name — edge-trim + internal collapse; converter trims on write, collation compares case-insensitively on read.
        var artist = new Artist { Name = "  Guns  N' Roses  ", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        var queen = new Artist { Name = "  Queen  ", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        _db.Set<Artist>().AddRange(artist, queen);
        await _db.SaveChangesAsync();

        var song = new Song
        {
            ArtistId = queen.Id,
            Title = "  Bohemian  Rhapsody ",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Set<Song>().Add(song);
        await _db.SaveChangesAsync();

        var reloadedPerson = await _db.Set<Person>().AsNoTracking().FirstAsync(p => p.Id == person.Id);
        Assert.Equal("John Doe", reloadedPerson.FullName);

        var reloadedNoEmail = await _db.Set<Person>().AsNoTracking().FirstAsync(p => p.Id == noEmail.Id);
        Assert.Null(reloadedNoEmail.Email);

        var reloadedArtist = await _db.Set<Artist>().AsNoTracking().FirstAsync(a => a.Id == artist.Id);
        Assert.Equal("Guns N' Roses", reloadedArtist.Name);

        var found = await _db.Set<Artist>().AsNoTracking().FirstOrDefaultAsync(a => a.Name == "QUEEN");
        Assert.NotNull(found);
        Assert.Equal("Queen", found.Name);

        var reloadedSong = await _db.Set<Song>().AsNoTracking().FirstAsync(s => s.Id == song.Id);
        Assert.Equal("Bohemian Rhapsody", reloadedSong.Title);
    }
}
