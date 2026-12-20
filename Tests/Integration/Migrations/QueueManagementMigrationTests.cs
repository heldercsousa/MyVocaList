using Microsoft.EntityFrameworkCore;
using MyVocaList.Infra;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Migrations;

/// <summary>Tests for the combined M1+M2 queue migration (RetireLegacyEventAndRestrictVenueFk).</summary>
public class QueueManagementMigrationTests : IAsyncLifetime
{
    private const string Suffix = "_RetireLegacyEventAndRestrictVenueFk";
    private AppDbContext _db = null!;
    public Task InitializeAsync() { _db = TestDbContextFactory.Create(); return Task.CompletedTask; }
    public async Task DisposeAsync() { await _db.DeleteTestDatabaseAsync(); await _db.DisposeAsync(); }

    private async Task MigrateToPreviousAsync()
    {
        var all = _db.Database.GetMigrations().ToList();
        var i = all.FindIndex(m => m.EndsWith(Suffix, StringComparison.Ordinal));
        await _db.Database.MigrateAsync(all[i - 1]);
    }

    private Task Sql(string s) => _db.Database.ExecuteSqlRawAsync(s);
    private Task<int> Scalar(string s) => _db.Database.SqlQueryRaw<int>(s).SingleAsync();


    private async Task SeedNewShapeAsync()
    {
        await Sql("INSERT INTO Venues (Id, Name) VALUES (9001, 'V')");
        await Sql("INSERT INTO People (Id, FullName, Participations, Absences) VALUES (1, 'P', 0, 0)");
        await Sql("INSERT INTO QueueManagementEvents (VenueId, Name, Status, Mode, CreatedAt, ModifiedAt, AccumulatedPausedSeconds) VALUES (9001,'E',0,0,CURRENT_TIMESTAMP,CURRENT_TIMESTAMP,0)");
    }

    private static string Entry(int status, int round) =>
        $"INSERT INTO QueueEntries (EventId, PersonId, Position, Status, Round, IsReady, PerformancePausedSeconds, CreatedAt, ModifiedAt) VALUES (1,1,1,{status},{round},0,0,CURRENT_TIMESTAMP,CURRENT_TIMESTAMP)";

    [Fact]
    public async Task M2_Up_OnDatabaseWithOldShapeRow_Applies()
    {
        // [AC] REQ-QUEUE-50: an old-shape event with Mode='VideoKaraoke' does not break the migration
        await MigrateToPreviousAsync();
        await Sql("INSERT INTO Venues (Id, Name) VALUES (9001, 'V')");
        await Sql("INSERT INTO QueueManagementEvents (VenueId, Name, Status, Mode, CreatedAt, ModifiedAt) VALUES (9001,'E',0,'VideoKaraoke',CURRENT_TIMESTAMP,CURRENT_TIMESTAMP)");
        await _db.Database.MigrateAsync();
        Assert.Equal(0, await Scalar("SELECT COUNT(*) AS Value FROM QueueManagementEvents"));
    }

    [Fact]
    public async Task M2_Up_AddsColumns_AndDropsPerformanceDurationMinutes()
    {
        // [AC] REQ-QUEUE-33: new queue entry columns exist, the minutes column is gone
        await _db.Database.MigrateAsync();
        var cols = await _db.Database.SqlQueryRaw<string>("SELECT name AS Value FROM pragma_table_info('QueueEntries')").ToListAsync();
        Assert.Contains("Round", cols);
        Assert.Contains("IsReady", cols);
        Assert.Contains("PerformancePausedSeconds", cols);
        Assert.Contains("PerformanceDurationSeconds", cols);
        Assert.DoesNotContain("PerformanceDurationMinutes", cols);
    }

    [Fact]
    public async Task DuplicatePersonEventRound_IsRejected_ByUniqueIndex()
    {
        // [AC] REQ-QUEUE-53: same person, event and round cannot repeat
        await _db.Database.MigrateAsync();
        await SeedNewShapeAsync();
        await Sql(Entry(2, 1));
        await Assert.ThrowsAnyAsync<Exception>(() => Sql(Entry(2, 1)));
    }

    [Fact]
    public async Task DirectDeleteOfEventWithEntries_Fails_RowsIntact()
    {
        // [AC] REQ-QUEUE-56: event delete is Restrict
        await _db.Database.MigrateAsync();
        await SeedNewShapeAsync();
        await Sql(Entry(0, 1));
        await Assert.ThrowsAnyAsync<Exception>(() => Sql("DELETE FROM QueueManagementEvents WHERE Id = 1"));
        Assert.Equal(1, await Scalar("SELECT COUNT(*) AS Value FROM QueueEntries"));
    }

    [Fact]
    public async Task DirectDeleteOfPersonWithEntries_Fails_RowsIntact()
    {
        // [AC] REQ-QUEUE-52: person delete is Restrict
        await _db.Database.MigrateAsync();
        await SeedNewShapeAsync();
        await Sql(Entry(0, 1));
        await Assert.ThrowsAnyAsync<Exception>(() => Sql("DELETE FROM People WHERE Id = 1"));
        Assert.Equal(1, await Scalar("SELECT COUNT(*) AS Value FROM QueueEntries"));
    }

    [Fact]
    public async Task DoneAndNextRoundWaiting_ForSamePerson_Coexist()
    {
        // [AC] REQ-QUEUE-18: a finished round-1 entry and a waiting round-2 entry coexist
        await _db.Database.MigrateAsync();
        await SeedNewShapeAsync();
        await Sql(Entry(2, 1));
        await Sql(Entry(0, 2));
        Assert.Equal(2, await Scalar("SELECT COUNT(*) AS Value FROM QueueEntries"));
    }
}
