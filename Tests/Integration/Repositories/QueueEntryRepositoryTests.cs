using Microsoft.EntityFrameworkCore;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entity;
using MyVocaList.Infra;
using MyVocaList.Infra.Repository;
using MyVocaList.Tests.Infrastructure;
using QEntry = MyVocaList.Domain.Entities.QueueEntry;
using QEvent = MyVocaList.Domain.Entities.Event;

namespace MyVocaList.Tests.Integration.Repositories;

public class QueueEntryRepositoryTests : IAsyncLifetime
{
    private AppDbContext _db = null!;
    private QueueEntryRepository _repo = null!;
    private int _eventId;
    private int _personId;

    public async Task InitializeAsync()
    {
        _db = TestDbContextFactory.Create();
        await _db.Database.MigrateAsync();
        var venue = new Venue { Name = "V" };
        var person = new Person { FullName = "Ana" };
        _db.AddRange(venue, person);
        await _db.SaveChangesAsync();
        var ev = new QEvent { Name = "Night", VenueId = venue.Id, Venue = null!, CreatedAt = DateTime.UtcNow, ModifiedAt = DateTime.UtcNow };
        _db.Entry(ev).State = EntityState.Added;
        await _db.SaveChangesAsync();
        _eventId = ev.Id;
        _personId = person.Id;
        _db.ChangeTracker.Clear();
        _repo = new QueueEntryRepository(_db);
    }

    public async Task DisposeAsync()
    {
        await _db.DeleteTestDatabaseAsync();
        await _db.DisposeAsync();
    }

    private async Task<QEntry> SeedEntryAsync(int position = 1, int round = 1, QueueEntryStatus status = QueueEntryStatus.Waiting, int? personId = null, int? songId = null)
    {
        var e = new QEntry
        {
            EventId = _eventId, PersonId = personId ?? _personId, SongId = songId, Position = position,
            Round = round, Status = status, Event = null!, Person = null!,
        };
        await _repo.AddAsync(e);
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
        return e;
    }

    private async Task<int> SeedPersonAsync(string name)
    {
        var p = new Person { FullName = name };
        _db.Add(p);
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
        return p.Id;
    }

    private async Task<int> SeedSongAsync()
    {
        var artist = new Artist { Name = "Art" };
        _db.Add(artist);
        await _db.SaveChangesAsync();
        var song = new Song { Title = "Tune", ArtistId = artist.Id };
        _db.Add(song);
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
        return song.Id;
    }

    [Fact]
    public async Task AnyForEventAsync_EntryInAnyStatus_ReturnsTrue()
    {
        // [AC] REQ-QUEUE-04c: an event with entries in any status is reported as having entries
        await SeedEntryAsync(status: QueueEntryStatus.Removed);
        Assert.True(await _repo.AnyForEventAsync(_eventId));
        Assert.False(await _repo.AnyForEventAsync(_eventId + 100));
    }

    [Fact]
    public async Task AnyForPersonAsync_PersonWithEntryInAnyStatus_ReturnsTrue()
    {
        // [AC] REQ-QUEUE-52: a person with an entry in any status cannot be deleted
        await SeedEntryAsync(status: QueueEntryStatus.Done);
        Assert.True(await _repo.AnyForPersonAsync(_personId));
    }

    [Fact]
    public async Task AnyForPersonAsync_PersonWithoutEntries_ReturnsFalse()
    {
        // [AC] REQ-QUEUE-52: a person without entries may be deleted
        Assert.False(await _repo.AnyForPersonAsync(_personId));
    }

    [Fact]
    public async Task GetByEventAsync_ReturnsPositionOrder()
    {
        // [AC] REQ-QUEUE-33: entries come back ordered by Position
        await SeedEntryAsync(position: 3, personId: await SeedPersonAsync("P3"));
        await SeedEntryAsync(position: 1, personId: await SeedPersonAsync("P1"));
        await SeedEntryAsync(position: 2, personId: await SeedPersonAsync("P2"));
        var list = await _repo.GetByEventAsync(_eventId);
        Assert.Equal([1, 2, 3], list.Select(e => e.Position).ToArray());
        Assert.NotNull(list[0].Person);
    }

    [Fact]
    public async Task GetMaxRoundAsync_CountsRemovedAndAbsent()
    {
        // [AC] REQ-QUEUE-19a: the next round counts Removed and Absent entries too
        Assert.Equal(0, await _repo.GetMaxRoundAsync(_eventId, _personId));
        await SeedEntryAsync(position: 1, round: 1, status: QueueEntryStatus.Done);
        await SeedEntryAsync(position: 2, round: 2, status: QueueEntryStatus.Absent);
        await SeedEntryAsync(position: 3, round: 3, status: QueueEntryStatus.Removed);
        Assert.Equal(3, await _repo.GetMaxRoundAsync(_eventId, _personId));
    }

    [Fact]
    public async Task UpdateRangeAsync_SetsModifiedAt()
    {
        // [AC] REQ-QUEUE-33: repositories set ModifiedAt on every write
        var seeded = await SeedEntryAsync();
        var before = (await _repo.GetByIdAsync(seeded.Id))!;
        var oldModified = before.ModifiedAt;
        await Task.Delay(20);
        before.Status = QueueEntryStatus.Singing;
        await _repo.UpdateRangeAsync([before]);
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
        var after = (await _repo.GetByIdAsync(seeded.Id))!;
        Assert.True(after.ModifiedAt > oldModified);
        Assert.Equal(QueueEntryStatus.Singing, after.Status);
    }

    [Fact]
    public async Task PickVideoIdAsync_LatestLastUsedWins_NeverUsedLast_ThenPlayCount_ThenAddedAt()
    {
        // [AC] REQ-QUEUE-54: latest LastUsedAt, never-used last, then PlayCount, then AddedAt
        var songId = await SeedSongAsync();
        var t = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        _db.AddRange(
            new SongKaraokeUrl { VideoId = "never", SongId = songId, PlayCount = 99, AddedAt = t.AddDays(9) },
            new SongKaraokeUrl { VideoId = "old", SongId = songId, PlayCount = 1, LastUsedAt = t, AddedAt = t },
            new SongKaraokeUrl { VideoId = "recentLow", SongId = songId, PlayCount = 1, LastUsedAt = t.AddDays(5), AddedAt = t },
            new SongKaraokeUrl { VideoId = "tieHighCount", SongId = songId, PlayCount = 7, LastUsedAt = t.AddDays(5), AddedAt = t });
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
        Assert.Equal("tieHighCount", await _repo.PickVideoIdAsync(songId));

        _db.Add(new SongKaraokeUrl { VideoId = "tieNewer", SongId = songId, PlayCount = 7, LastUsedAt = t.AddDays(5), AddedAt = t.AddDays(1) });
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
        Assert.Equal("tieNewer", await _repo.PickVideoIdAsync(songId));
    }

    [Fact]
    public async Task PickVideoIdAsync_DoesNotWrite_PlayCountOrLastUsedAt()
    {
        // [AC] REQ-QUEUE-54: the queue only reads SongKaraokeUrls
        var songId = await SeedSongAsync();
        _db.Add(new SongKaraokeUrl { VideoId = "v1", SongId = songId, PlayCount = 2, AddedAt = DateTime.UtcNow });
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
        await _repo.PickVideoIdAsync(songId);
        await _db.SaveChangesAsync();
        var row = await _db.SongKaraokeUrls.AsNoTracking().SingleAsync();
        Assert.Equal(2, row.PlayCount);
        Assert.Null(row.LastUsedAt);
    }
}
