using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Domain.UnitOfWork;
using MyVocaList.Infra.Repository;
using MyVocaList.Services;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.UnitOfWork;

/// <summary>Real SQLite: the snapshot loads through the real (NoTracking) repositories (REQ-QUEUE-33).</summary>
public class QueueSnapshotPersistenceTests : IAsyncLifetime
{
    private static readonly DateTime Now = new(2026, 12, 20, 22, 0, 0, DateTimeKind.Utc);
    private UnitOfWorkTestHost _host = null!;
    private int _eventId;
    private int _songId;

    public async Task InitializeAsync()
    {
        _host = UnitOfWorkTestHost.Create(s =>
        {
            s.AddScoped<IQueueEntryRepository, QueueEntryRepository>();
            s.AddScoped<IEventRepository, EventRepository>();
        });
        var venue = new Venue { Name = "V" };
        var artist = new Artist { Name = "Artist" };
        _host.Db.AddRange(venue, artist);
        await _host.Db.SaveChangesAsync();
        var song = new Song { Title = "Song", ArtistId = artist.Id };
        _host.Db.Add(song);
        await _host.Db.SaveChangesAsync();
        _songId = song.Id;

        var ev = new Event
        {
            Name = "Night", VenueId = venue.Id, Venue = null!, Status = EventStatus.Paused,
            ActualStartTime = Now.AddMinutes(-60), PausedAt = Now.AddMinutes(-10), AccumulatedPausedSeconds = 300,
            CreatedAt = DateTime.UtcNow, ModifiedAt = DateTime.UtcNow,
        };
        _host.Db.Entry(ev).State = EntityState.Added;
        await _host.Db.SaveChangesAsync();
        _eventId = ev.Id;

        for (var i = 0; i < 5; i++)
            await SeedAsync(QueueEntryStatus.Done, i, 1, durationSeconds: 120);
        await SeedAsync(QueueEntryStatus.Singing, 0, 3, start: Now.AddMinutes(-20), songId: _songId);
        await SeedAsync(QueueEntryStatus.Waiting, 0, 2);
        await SeedAsync(QueueEntryStatus.Waiting, 1, 2);
        await SeedAsync(QueueEntryStatus.Absent, 0, 1);
        _host.Db.ChangeTracker.Clear();
    }

    public async Task DisposeAsync() => await _host.DisposeAsync();

    private async Task SeedAsync(QueueEntryStatus status, int position, int round, int? durationSeconds = null, DateTime? start = null, int? songId = null)
    {
        var person = new Person { FullName = $"Person {position}-{status}" };
        _host.Db.Add(person);
        await _host.Db.SaveChangesAsync();
        var entry = new QueueEntry
        {
            EventId = _eventId, PersonId = person.Id, Position = position, Status = status, Round = round,
            PerformanceStartTime = start, PerformanceDurationSeconds = durationSeconds, SongId = songId,
            Event = null!, Person = null!, CreatedAt = DateTime.UtcNow, ModifiedAt = DateTime.UtcNow,
        };
        _host.Db.Entry(entry).State = EntityState.Added;
        await _host.Db.SaveChangesAsync();
    }

    private QueueService NewService() =>
        new(_host.Resolve<IUnitOfWork>(), new Mock<IQueueUndoService>().Object, new QueueEstimateService());

    // [AC] REQ-QUEUE-33: a paused event reloaded in a new scope keeps the frozen elapsed time and estimate
    [Fact]
    public async Task GetSnapshotAsync_PausedEventReloadedInNewScope_ElapsedAndEstimateUnchanged()
    {
        var first = await NewService().GetSnapshotAsync(_eventId, Now);
        var later = await NewService().GetSnapshotAsync(_eventId, Now.AddMinutes(30));

        Assert.Equal(TimeSpan.FromMinutes(45), first.Elapsed); // PausedAt - start - accumulated
        Assert.Equal(first.Elapsed, later.Elapsed);
        Assert.NotNull(first.EstimatedCompletion);
        Assert.Equal(first.EstimatedCompletion, later.EstimatedCompletion);
    }

    // [AC] REQ-QUEUE-33: the queue survives a new scope with the same order, rounds and timers
    [Fact]
    public async Task Snapshot_QueueSurvivesNewScope_SameOrderRoundTimers()
    {
        var s = await NewService().GetSnapshotAsync(_eventId, Now);

        Assert.Equal(3, s.Round);
        Assert.NotNull(s.NowSinging);
        Assert.Equal(Now.AddMinutes(-20), s.NowSinging!.PerformanceStartTime);
        Assert.Equal("Song", s.NowSinging.SongTitle);
        Assert.Equal("Artist", s.NowSinging.ArtistName);
        Assert.Equal([0, 1], s.Waiting.Select(w => w.Position));
        Assert.Equal(2, s.Waiting.Count);
        Assert.Equal(5, s.DoneCount);
        Assert.Equal(1, s.AbsentCount);
    }
}
