using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MyVocaList.Infra;
using MyVocaList.Infra.Migrations;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Migrations;

/// <summary>
/// Tests the data-only <c>BackfillDerivedCatalogRows</c> migration (REQ-CATPROP-09). Real SQLite temp file via
/// <see cref="TestDbContextFactory"/>: migrate to the previous migration, seed with raw SQL, migrate to latest, assert.
/// </summary>
public class CatalogBackfillMigrationTests : IAsyncDisposable
{
    private const string PreviousMigration = "20261120031836_RemoveSongVersionAndFeaturedArtists";
    private const string BackfillMigration = "20261120052950_BackfillDerivedCatalogRows";
    private const string Stamp = "'2026-01-01 00:00:00'";

    private readonly List<AppDbContext> _contexts = [];

    private async Task<AppDbContext> MigratedToPreviousAsync()
    {
        var db = TestDbContextFactory.Create();
        _contexts.Add(db);
        await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);
        return db;
    }

    private static Task ExecAsync(AppDbContext db, string sql) => db.Database.ExecuteSqlRawAsync(sql);

    private static Task SeedArtistAsync(AppDbContext db, int id, string name)
        => ExecAsync(db, $"INSERT INTO Artists (Id, Name, CreatedAt, UpdatedAt) VALUES ({id}, '{name}', {Stamp}, {Stamp})");

    private static Task SeedSongAsync(AppDbContext db, int id, int artistId, string title)
        => ExecAsync(db, $"INSERT INTO Songs (Id, ArtistId, Title, CreatedAt, UpdatedAt) VALUES ({id}, {artistId}, '{title}', {Stamp}, {Stamp})");

    private static async Task<List<string>> CatalogRowsAsync(AppDbContext db)
        => await db.Database.SqlQueryRaw<string>("SELECT ArtistId || '|' || SongId AS Value FROM Catalog ORDER BY ArtistId, SongId").ToListAsync();

    private static Task MigrateToBackfillAsync(AppDbContext db) => db.GetService<IMigrator>().MigrateAsync(BackfillMigration);

    [Fact]
    public async Task Backfill_AddsMissingDerivedRows_KeepsManualAndCoverRows()
    {
        // [AC] REQ-CATPROP-09: every song gets its derived row once; an existing manual author row is not duplicated; cover rows are untouched
        var db = await MigratedToPreviousAsync();
        await SeedArtistAsync(db, 1, "Queen");
        await SeedArtistAsync(db, 2, "Muse");
        await SeedSongAsync(db, 1, 1, "One");    // no catalog row: gets (1,1)
        await SeedSongAsync(db, 2, 2, "Two");    // manual author row already present: stays single
        await SeedSongAsync(db, 3, 1, "Three");  // no catalog row: gets (1,3); Muse covers it, (2,3) survives
        await ExecAsync(db, "INSERT INTO Catalog (ArtistId, SongId) VALUES (2, 2)");
        await ExecAsync(db, "INSERT INTO Catalog (ArtistId, SongId) VALUES (2, 3)");

        await MigrateToBackfillAsync(db);

        Assert.Equal(["1|1", "1|3", "2|2", "2|3"], await CatalogRowsAsync(db));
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
