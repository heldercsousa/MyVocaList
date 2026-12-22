using Microsoft.EntityFrameworkCore;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.Entity;
using MyVocaList.Infra;
using MyVocaList.Infra.Repository;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Repositories;

public class EventRepositoryTests : IAsyncLifetime
{
    private AppDbContext _db = null!;
    private EventRepository _repo = null!;
    private int _venueId;

    public async Task InitializeAsync()
    {
        _db = TestDbContextFactory.Create();
        await _db.Database.MigrateAsync();
        var venue = new Venue { Name = "Test Venue" };
        _db.Venues.Add(venue);
        await _db.SaveChangesAsync();
        _venueId = venue.Id;
        _repo = new EventRepository(_db);
    }

    public async Task DisposeAsync()
    {
        await _db.DeleteTestDatabaseAsync();
        await _db.DisposeAsync();
    }

    private Task<Event> AddEventAsync(string name, DateTime? start, EventStatus status = EventStatus.Created) =>
        _repo.AddAsync(new Event { Name = name, VenueId = _venueId, ScheduledStartTime = start, Status = status, Venue = null! });

    [Fact]
    public async Task GetPagedForListAsync_OrdersByScheduledStartDescending()
    {
        // [AC] REQ-QUEUE-01: events listed newest scheduled start first
        await AddEventAsync("Old", new DateTime(2026, 1, 1, 20, 0, 0));
        await AddEventAsync("New", new DateTime(2026, 3, 1, 20, 0, 0));
        await AddEventAsync("Mid", new DateTime(2026, 2, 1, 20, 0, 0));

        var (items, total) = await _repo.GetPagedForListAsync(1, 10, null);

        Assert.Equal(3, total);
        Assert.Equal(["New", "Mid", "Old"], items.Select(i => i.Name));
    }

    [Fact]
    public async Task GetPagedForListAsync_ProjectsEntryCount()
    {
        // [AC] REQ-QUEUE-04d: list rows carry the number of queue entries
        var ev = await AddEventAsync("Night", new DateTime(2026, 1, 1, 20, 0, 0));
        var person = new Person("Singer");
        var person2 = new Person("Singer Two");
        _db.People.AddRange(person, person2);
        await _db.SaveChangesAsync();
        _db.QueueEntries.AddRange(
            new QueueEntry { EventId = ev.Id, PersonId = person.Id, Position = 1, Event = null!, Person = null! },
            new QueueEntry { EventId = ev.Id, PersonId = person2.Id, Position = 2, Event = null!, Person = null! });
        await _db.SaveChangesAsync();

        var (items, _) = await _repo.GetPagedForListAsync(1, 10, null);

        Assert.Equal(2, items.Single().EntryCount);
        Assert.Equal("Test Venue", items.Single().VenueName);
    }

    [Fact]
    public async Task NameExistsAtVenueOnDateAsync_DifferentCaseAndAccent_ReturnsTrue()
    {
        // [AC] REQ-QUEUE-02: event name unique per venue and date, case and accent insensitive
        await AddEventAsync("Noite Esp\u00e9cial", new DateTime(2026, 5, 10, 21, 0, 0));

        var exists = await _repo.NameExistsAtVenueOnDateAsync("NOITE ESPECIAL", _venueId, new DateTime(2026, 5, 10, 8, 0, 0), null);

        Assert.True(exists);
    }

    [Fact]
    public async Task NameExistsAtVenueOnDateAsync_SameNameOtherDate_ReturnsFalse()
    {
        // [AC] REQ-QUEUE-02: same name on another date is allowed
        await AddEventAsync("Noite", new DateTime(2026, 5, 10, 21, 0, 0));

        var exists = await _repo.NameExistsAtVenueOnDateAsync("Noite", _venueId, new DateTime(2026, 5, 11, 21, 0, 0), null);

        Assert.False(exists);
    }

    [Fact]
    public async Task StartIfNoneRunningAsync_OtherEventPaused_ReturnsFalseAndChangesNothing()
    {
        // [AC] REQ-QUEUE-06a: only one event may be Started or Paused at a time
        await AddEventAsync("Paused", new DateTime(2026, 1, 1), EventStatus.Paused);
        var target = await AddEventAsync("Target", new DateTime(2026, 1, 2));

        var started = await _repo.StartIfNoneRunningAsync(target.Id, DateTime.UtcNow);

        Assert.False(started);
        var reloaded = await _repo.GetByIdAsync(target.Id);
        Assert.Equal(EventStatus.Created, reloaded!.Status);
        Assert.Null(reloaded.ActualStartTime);
    }
}
