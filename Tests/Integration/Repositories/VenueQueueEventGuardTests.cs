using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MyVocaList.Infra;
using MyVocaList.Infra.Repository;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Repositories;

public class VenueQueueEventGuardTests : IAsyncLifetime
{
    private AppDbContext _db = null!;

    public async Task InitializeAsync()
    {
        _db = TestDbContextFactory.Create();
        await _db.Database.MigrateAsync();
        await _db.Database.ExecuteSqlRawAsync("INSERT INTO Venues (Id, Name) VALUES (9001, 'Guard Venue')");
        await _db.Database.ExecuteSqlRawAsync(
            "INSERT INTO QueueManagementEvents (VenueId, Name, Status, Mode, CreatedAt, ModifiedAt, AccumulatedPausedSeconds) " +
            "SELECT Id, 'Night', 0, 0, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 0 FROM Venues WHERE Name = 'Guard Venue'");
    }

    public async Task DisposeAsync()
    {
        await _db.DeleteTestDatabaseAsync();
        await _db.DisposeAsync();
    }

    [Fact]
    public async Task GetByIdsWithHasEventsAsync_VenueWithQueueEvent_ReturnsEventCountOne()
    {
        // [AC] REQ-QUEUE-51: a venue with a queue event reports one event
        var venueId = 9001;
        var result = await new VenueRepository(_db).GetByIdsWithHasEventsAsync([venueId]);
        Assert.Equal(1, result.Single().eventCount);
    }

    [Fact]
    public async Task DirectDeleteOfVenueRow_WithQueueEvent_ThrowsForeignKeyViolation_EventsIntact()
    {
        // [AC] REQ-QUEUE-51: deleting a venue with a queue event fails at database level
        // [AC] REQ-QUEUE-56: the venue FK is Restrict
        var ex = await Assert.ThrowsAnyAsync<Exception>(() =>
            _db.Database.ExecuteSqlRawAsync("DELETE FROM Venues WHERE Name = 'Guard Venue'"));
        Assert.Contains("FOREIGN KEY", ex.ToString(), StringComparison.OrdinalIgnoreCase);
        var count = await _db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM QueueManagementEvents").SingleAsync();
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task LegacyTables_AreDropped()
    {
        // [AC] REQ-QUEUE-05: legacy Events and EventParticipations tables no longer exist
        var n = await _db.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM sqlite_master WHERE type='table' AND name IN ('Events','EventParticipations')").SingleAsync();
        Assert.Equal(0, n);
    }
}
