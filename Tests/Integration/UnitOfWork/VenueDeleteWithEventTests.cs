using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyVocaList.Domain.Entities;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.UnitOfWork;

/// <summary>Real-SQLite service-level check of the venue-delete restriction against a queue Event.</summary>
public class VenueDeleteWithEventTests
{
    [Fact]
    // [AC] REQ-QUEUE-51: a venue with a queue event cannot be deleted; the event stays.
    public async Task VenueService_DeleteVenueWithQueueEvent_IsRejectedAndEventKept()
    {
        await using var host = UnitOfWorkTestHost.Create();
        var venues = host.Resolve<IVenueService>();
        var factory = host.Resolve<IDbContextFactory<MyVocaList.Infra.AppDbContext>>();
        var venue = new Venue { Name = "Blue Bar" };
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Venues.Add(venue);
            await db.SaveChangesAsync();
            db.QueueManagementEvents.Add(new Event { Name = "Night", VenueId = venue.Id, Venue = null! });
            await db.SaveChangesAsync();
        }

        var (success, message) = await venues.DeleteVenuesAsync([venue.Id]);

        Assert.False(success);
        Assert.NotEmpty(message);
        await using var check = await factory.CreateDbContextAsync();
        Assert.Equal(1, await check.QueueManagementEvents.CountAsync(e => e.VenueId == venue.Id));
        Assert.Equal(1, await check.Venues.CountAsync(v => v.Id == venue.Id));
    }
}
