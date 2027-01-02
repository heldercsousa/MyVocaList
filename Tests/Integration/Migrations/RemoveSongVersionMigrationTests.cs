using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MyVocaList.Infra;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Migrations;

/// <summary>
/// Migration tests for <c>RemoveSongVersionAndFeaturedArtists</c> (REQ-RMV-03, REQ-RMV-04, REQ-RMV-05;
/// INV-RMV-1, INV-RMV-2). Real SQLite temp file via <see cref="TestDbContextFactory"/> (so the
/// NOCASE_NOACCENT collation of <c>CollationInterceptor</c> is registered), never the in-memory provider.
/// Temp databases are deleted on dispose.
/// </summary>
public class RemoveSongVersionMigrationTests : IAsyncDisposable
{
    private const string PreviousMigration = "20261116152258_AddSongLyricsOrigin";
    private const string NewMigrationName = "RemoveSongVersionAndFeaturedArtists";
    private const string Now = "2026-01-01 00:00:00";
    private const string SongsSelectTitles = "SELECT Id || '|' || Title AS Value FROM Songs ORDER BY Id";

    private readonly List<AppDbContext> _contexts = [];

    private async Task<AppDbContext> AtPreviousMigrationAsync()
    {
        var db = TestDbContextFactory.Create();
        _contexts.Add(db);
        await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);
        await db.Database.ExecuteSqlAsync($"INSERT INTO Artists (Id, Name, CreatedAt, UpdatedAt) VALUES (1, 'Metallica', {Now}, {Now})");
        return db;
    }

    private async Task<AppDbContext> MigratedToLatestAsync()
    {
        var db = TestDbContextFactory.Create();
        _contexts.Add(db);
        await db.GetService<IMigrator>().MigrateAsync();
        return db;
    }

    private static string NewMigrationId(AppDbContext db) =>
        db.Database.GetMigrations().SingleOrDefault(m => m.EndsWith("_" + NewMigrationName, StringComparison.Ordinal))
        ?? throw new InvalidOperationException($"Migration '{NewMigrationName}' not found.");

    private static Task InsertSongAsync(AppDbContext db, int id, string title, string version, string? featured = null)
        => db.Database.ExecuteSqlAsync(
            $"INSERT INTO Songs (Id, ArtistId, Title, Version, FeaturedArtists, CreatedAt, UpdatedAt) VALUES ({id}, 1, {title}, {version}, {featured}, {Now}, {Now})");

    private static async Task<List<string>> RowsAsync(AppDbContext db, string sql)
        => await db.Database.SqlQueryRaw<string>(sql).ToListAsync();

    private static async Task<List<string>> ColumnsAsync(AppDbContext db, string table)
        => await RowsAsync(db, $"SELECT name AS Value FROM pragma_table_info('{table}')");

    // ---- REQ-RMV-03 / REQ-RMV-02: schema after the migration ----

    // ---- REQ-RMV-04: rename rules on colliding rows ----

    [Fact]
    public async Task Rename_AllCollisionRulesAppliedInOneMigration_TitlesAndSuffixesAsSpecified()
    {
        // [AC] REQ-RMV-04 (a): the empty-Version row with the lowest Id keeps its title; a whitespace-only Version counts as empty
        // [AC] REQ-RMV-04 (b): the suffix is ' (' + trimmed Version + ')'
        // [AC] REQ-RMV-04 (c): a row still colliding after rule (b) gets ' #<Id>'
        // [AC] REQ-RMV-04 (d): title plus suffix is at most 250 characters; the suffix is never cut
        // [AC] REQ-RMV-04 (e): the migration never fails because of duplicates, even when a rename would collide under the old 3-column index
        // [AC] REQ-RMV-04: without collisions only the columns are dropped and no title changes
        var longTitle = new string('d', 250);
        var db = await AtPreviousMigrationAsync();
        // Each scenario uses its own title and Id range so the collision groups stay independent.
        // (a) no empty Version keeps lowest-Id title; whitespace-only Version counts as empty; rule (c) on Id 3.
        await InsertSongAsync(db, 1, "A", "Live");
        await InsertSongAsync(db, 2, "A", "");
        await InsertSongAsync(db, 3, "A", "   ");
        // (b) suffix uses trimmed Version.
        await InsertSongAsync(db, 4, "B", "");
        await InsertSongAsync(db, 5, "B", "  Live  ");
        // (c) row colliding with a pre-existing row gets ' #<Id>'.
        await InsertSongAsync(db, 6, "C (Live)", "");
        await InsertSongAsync(db, 7, "C", "");
        await InsertSongAsync(db, 8, "C", "Live");
        // (d) long title: suffix stays intact at most 250 characters.
        await InsertSongAsync(db, 9, longTitle, "");
        await InsertSongAsync(db, 10, longTitle, "Live");
        await InsertSongAsync(db, 11, longTitle, "   "); // whitespace-only: empty after trim, distinct under the old 3-column index
        // (e) rename would collide under the old 3-column index; must not fail.
        await InsertSongAsync(db, 12, "E", "Live");
        await InsertSongAsync(db, 13, "E (Live)", "Live");
        await InsertSongAsync(db, 14, "E", "");
        // No collision in the rest: no-empty-Version lowest-Id case, then a plain no-collision pair.
        await InsertSongAsync(db, 15, "F", "Live");
        await InsertSongAsync(db, 16, "F", "Demo");
        await InsertSongAsync(db, 17, "G One", "");
        await InsertSongAsync(db, 18, "G Two", "Live", "Featuring Someone");

        await db.GetService<IMigrator>().MigrateAsync();

        var expected = new List<string>
        {
            "1|A (Live)",
            "2|A",
            "3|A #3",
            "4|B",
            "5|B (Live)",
            "6|C (Live)",
            "7|C",
            "8|C (Live) #8",
            "9|" + longTitle,
            "10|" + new string('d', 250 - " (Live)".Length) + " (Live)",
            "11|" + new string('d', 250 - " #11".Length) + " #11",
            "12|E (Live)",
            "13|E (Live) #13",
            "14|E",
            "15|F",
            "16|F (Demo)",
            "17|G One",
            "18|G Two",
        };
        Assert.Equal(expected, await RowsAsync(db, SongsSelectTitles));
    }

    // ---- REQ-RMV-03 / INV-RMV-2: row and foreign-key integrity ----

    [Fact]
    public async Task Up_RowCountAndForeignKeyRowsUnchanged_ForeignKeyCheckEmpty()
    {
        // [AC] REQ-RMV-03, INV-RMV-2: the row count is unchanged, foreign-key rows still point at the kept songs, PRAGMA foreign_key_check is empty
        var db = await AtPreviousMigrationAsync();
        await InsertSongAsync(db, 1, "One", "");
        await InsertSongAsync(db, 2, "Two", "Live");
        await InsertSongAsync(db, 3, "Two", "Demo");
        await db.Database.ExecuteSqlAsync($"INSERT INTO Catalog (ArtistId, SongId) VALUES (1, 2)");
        await db.Database.ExecuteSqlAsync($"INSERT INTO SongKaraokeUrls (SongId, VideoId, PlayCount) VALUES (3, 'vid-3', 0)");

        // Pinned to this migration: later data migrations (BackfillDerivedCatalogRows) legitimately add Catalog rows.
        await db.GetService<IMigrator>().MigrateAsync(NewMigrationId(db));

        Assert.Equal(["1", "2", "3"], await RowsAsync(db, "SELECT Id AS Value FROM Songs ORDER BY Id"));
        Assert.Equal(["1|2"], await RowsAsync(db, "SELECT ArtistId || '|' || SongId AS Value FROM Catalog"));
        Assert.Equal(["3|vid-3"], await RowsAsync(db, "SELECT SongId || '|' || VideoId AS Value FROM SongKaraokeUrls"));
        Assert.Empty(await RowsAsync(db, "SELECT \"table\" AS Value FROM pragma_foreign_key_check"));
    }

    // ---- REQ-RMV-05: Down ----

    public async ValueTask DisposeAsync()
    {
        var connectionStrings = _contexts.Select(c => c.Database.GetConnectionString()).ToList();
        foreach (var c in _contexts) await c.DisposeAsync();
        foreach (var cs in connectionStrings)
            SqliteTestDatabase.Delete(cs);
        GC.SuppressFinalize(this);
    }
}
