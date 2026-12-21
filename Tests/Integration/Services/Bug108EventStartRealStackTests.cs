using Microsoft.EntityFrameworkCore;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Services;

/// <summary>BUG-108: "Start event" threw "already in a transaction" because the repository opened its own
/// transaction inside the UnitOfWork one. Real UnitOfWork, real repositories, real SQLite.</summary>
public class Bug108EventStartRealStackTests
{
    private static async Task<int> SeedEventAsync(UnitOfWorkTestHost host, string name, EventStatus status = EventStatus.Created)
    {
        var db = host.Db;
        var venue = await db.Venues.FirstOrDefaultAsync() ?? new Venue { Name = "Test Venue" };
        if (venue.Id == 0) { db.Venues.Add(venue); await db.SaveChangesAsync(); }
        var e = new Event { Name = name, VenueId = venue.Id, Status = status, Venue = null! };
        db.QueueManagementEvents.Add(e);
        await db.SaveChangesAsync();
        return e.Id;
    }

    [Fact]
    public async Task StartAsync_RealUnitOfWork_StartsEvent()
    {
        // [AC] REQ-QUEUE-06: starting a Created event sets status Started and records the actual start
        await using var host = UnitOfWorkTestHost.Create();
        var id = await SeedEventAsync(host, "Night 1");

        var (success, _, entity) = await host.Resolve<IEventService>().StartAsync(id);

        Assert.True(success);
        Assert.Equal(EventStatus.Started, entity!.Status);
        var stored = await host.Db.QueueManagementEvents.AsNoTracking().SingleAsync(e => e.Id == id);
        Assert.Equal(EventStatus.Started, stored.Status);
        Assert.NotNull(stored.ActualStartTime);
    }

    [Fact]
    public async Task StartAsync_RealUnitOfWork_SecondEventRejectedWhileOneRuns()
    {
        // [AC] REQ-QUEUE-06a: another Started or Paused event rejects the start and changes nothing
        await using var host = UnitOfWorkTestHost.Create();
        var first = await SeedEventAsync(host, "Night 1");
        var second = await SeedEventAsync(host, "Night 2");
        var service = host.Resolve<IEventService>();

        Assert.True((await service.StartAsync(first)).success);
        var (success, message, _) = await service.StartAsync(second);

        Assert.False(success);
        Assert.Equal("Another event is running. End it first.", message);
        var stored = await host.Db.QueueManagementEvents.AsNoTracking().SingleAsync(e => e.Id == second);
        Assert.Equal(EventStatus.Created, stored.Status);
    }
}
