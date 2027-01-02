using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MyVocaList.Infra;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Migrations;

/// <summary>
/// Tests the <c>PersonBirthDayMonth</c> migration (REQ-BDAY-08). Real SQLite temp file via
/// <see cref="TestDbContextFactory"/>: migrate to the previous migration, seed raw <c>BirthdayDayMonth</c> values,
/// migrate to latest, assert the converted <c>BirthDay</c>/<c>BirthMonth</c> columns.
/// </summary>
public class PersonBirthDayMonthMigrationTests : IAsyncDisposable
{
    private const string PreviousMigration = "20261120052950_BackfillDerivedCatalogRows";

    private readonly List<AppDbContext> _contexts = [];

    private async Task<AppDbContext> MigratedToPreviousAsync()
    {
        var db = TestDbContextFactory.Create();
        _contexts.Add(db);
        await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);
        return db;
    }

    private static Task SeedPersonAsync(AppDbContext db, int id, string? birthdayDayMonth)
    {
        var value = birthdayDayMonth is null ? "NULL" : $"'{birthdayDayMonth}'";
        // Email is set on every seeded row, including rows whose malformed birthday converts to NULL.
        return db.Database.ExecuteSqlRawAsync(
            $"INSERT INTO People (Id, FullName, Email, BirthdayDayMonth, Participations, Absences) VALUES ({id}, 'Singer {id}', 'singer{id}@example.com', {value}, 0, 0)");
    }

    private static async Task<List<string>> ConvertedRowsAsync(AppDbContext db)
        => await db.Database.SqlQueryRaw<string>(
            "SELECT Id || '|' || COALESCE(CAST(BirthDay AS TEXT), '-') || '|' || COALESCE(CAST(BirthMonth AS TEXT), '-') AS Value FROM People ORDER BY Id")
            .ToListAsync();

    [Fact]
    public async Task Migration_BirthdayFormats_ConvertToDayAndMonthOrNull()
    {
        // [AC] REQ-BDAY-08: DD/MM and DDMM convert into BirthDay and BirthMonth; malformed, invalid-for-month and empty values become null; 29/02 is kept
        var db = await MigratedToPreviousAsync();
        await SeedPersonAsync(db, 1, "15/03");
        await SeedPersonAsync(db, 2, "1503");
        await SeedPersonAsync(db, 3, "ab/cd");
        await SeedPersonAsync(db, 4, "45/13");
        await SeedPersonAsync(db, 5, "30/02");
        await SeedPersonAsync(db, 6, "31/04");
        await SeedPersonAsync(db, 7, null);
        await SeedPersonAsync(db, 8, "29/02");

        await db.GetService<IMigrator>().MigrateAsync();

        Assert.Equal(
            ["1|15|3", "2|15|3", "3|-|-", "4|-|-", "5|-|-", "6|-|-", "7|-|-", "8|29|2"],
            await ConvertedRowsAsync(db));

        // The CHECK constraint (REQ-BDAY-07) is in place after the migration: a day without a month is rejected
        var act = () => db.Database.ExecuteSqlRawAsync(
            $"INSERT INTO People (FullName, BirthDay, BirthMonth, Participations, Absences) VALUES ('X', 15, NULL, 0, 0)");
        await Assert.ThrowsAsync<SqliteException>(act);
    }

    [Fact]
    public async Task Migration_PersonsWithoutEmailOrBirthday_MigrateToLatestWithDataPreserved()
    {
        // [AC] REQ-DUP-14: legacy rows with neither email nor a valid birthday must not abort the upgrade (BUG-090)
        var db = await MigratedToPreviousAsync();
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO People (Id, FullName, Email, BirthdayDayMonth, Participations, Absences) VALUES (1, 'No Contact', NULL, NULL, 0, 0)");
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO People (Id, FullName, Email, BirthdayDayMonth, Participations, Absences) VALUES (2, 'Bad Birthday', NULL, 'ab/cd', 0, 0)");
        await SeedPersonAsync(db, 3, "15/03");

        await db.GetService<IMigrator>().MigrateAsync();

        Assert.Equal(["1|-|-", "2|-|-", "3|15|3"], await ConvertedRowsAsync(db));
    }

    public async ValueTask DisposeAsync()
    {
        var connectionStrings = _contexts.Select(c => c.Database.GetConnectionString()).ToList();
        foreach (var c in _contexts) await c.DisposeAsync();
        foreach (var cs in connectionStrings)
            SqliteTestDatabase.Delete(cs);
        GC.SuppressFinalize(this);
    }
}
