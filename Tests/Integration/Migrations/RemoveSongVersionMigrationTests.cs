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
    public async Task Rename_EmptyVersionLowestIdKeepsTitle_WhitespaceVersionCountsAsEmpty()
    {
        // [AC] REQ-RMV-04 (a): the empty-Version row with the lowest Id keeps its title; a whitespace-only Version counts as empty
        var db = await AtPreviousMigrationAsync();
        await InsertSongAsync(db, 1, "X", "Live");
        await InsertSongAsync(db, 2, "X", "");
        await InsertSongAsync(db, 3, "X", "   ");

        await db.GetService<IMigrator>().MigrateAsync();

        // Id 1 gets rule (b); Id 3 has no suffix from rule (b), so rule (c) applies
        Assert.Equal(["1|X (Live)", "2|X", "3|X #3"], await RowsAsync(db, SongsSelectTitles));
    }

    [Fact]
    public async Task Rename_NoEmptyVersion_LowestIdKeepsTitle()
    {
        // [AC] REQ-RMV-04 (a): without any empty Version, the lowest-Id row keeps its title
        var db = await AtPreviousMigrationAsync();
        await InsertSongAsync(db, 1, "X", "Live");
        await InsertSongAsync(db, 2, "X", "Demo");

        await db.GetService<IMigrator>().MigrateAsync();

        Assert.Equal(["1|X", "2|X (Demo)"], await RowsAsync(db, SongsSelectTitles));
    }

    [Fact]
    public async Task Rename_SuffixUsesTrimmedVersion()
    {
        // [AC] REQ-RMV-04 (b): the suffix is ' (' + trimmed Version + ')'
        var db = await AtPreviousMigrationAsync();
        await InsertSongAsync(db, 1, "X", "");
        await InsertSongAsync(db, 2, "X", "  Live  ");

        await db.GetService<IMigrator>().MigrateAsync();

        Assert.Equal(["1|X", "2|X (Live)"], await RowsAsync(db, SongsSelectTitles));
    }

    [Fact]
    public async Task Rename_RowCollidingWithPreExistingRow_GetsIdSuffix()
    {
        // [AC] REQ-RMV-04 (c): a row still colliding after rule (b), here with a pre-existing row, gets ' #<Id>'
        var db = await AtPreviousMigrationAsync();
        await InsertSongAsync(db, 1, "X (Live)", "");
        await InsertSongAsync(db, 2, "X", "");
        await InsertSongAsync(db, 3, "X", "Live");

        await db.GetService<IMigrator>().MigrateAsync();

        Assert.Equal(["1|X (Live)", "2|X", "3|X (Live) #3"], await RowsAsync(db, SongsSelectTitles));
    }

    [Fact]
    public async Task Rename_TruncatesTitleSoSuffixStaysIntactAtMost250()
    {
        // [AC] REQ-RMV-04 (d): title plus suffix is at most 250 characters; the suffix is never cut
        var longTitle = new string('a', 250);
        var db = await AtPreviousMigrationAsync();
        await InsertSongAsync(db, 1, longTitle, "");
        await InsertSongAsync(db, 2, longTitle, "Live");
        await InsertSongAsync(db, 3, longTitle, "   "); // whitespace-only: empty after trim, distinct under the old 3-column index

        await db.GetService<IMigrator>().MigrateAsync();

        var expected = new[]
        {
            "1|" + longTitle,
            "2|" + new string('a', 250 - " (Live)".Length) + " (Live)",
            "3|" + new string('a', 250 - " #3".Length) + " #3",
        };
        Assert.Equal(expected, await RowsAsync(db, SongsSelectTitles));
    }

    [Fact]
    public async Task Rename_NeverFails_WhenRenamedTitleWouldCollideUnderTheOldThreeColumnIndex()
    {
        // [AC] REQ-RMV-04 (e): the migration never fails because of duplicates, even when a rename would collide under the old 3-column index
        var db = await AtPreviousMigrationAsync();
        await InsertSongAsync(db, 1, "X", "Live");
        await InsertSongAsync(db, 2, "X (Live)", "Live");
        await InsertSongAsync(db, 3, "X", "");

        await db.GetService<IMigrator>().MigrateAsync();

        Assert.Equal(["1|X (Live)", "2|X (Live) #2", "3|X"], await RowsAsync(db, SongsSelectTitles));
    }

    [Fact]
    public async Task Rename_NoCollisionDatabase_TitlesUnchanged()
    {
        // [AC] REQ-RMV-04: without collisions only the columns are dropped and no title changes
        var db = await AtPreviousMigrationAsync();
        await InsertSongAsync(db, 1, "One", "");
        await InsertSongAsync(db, 2, "Two", "Live", "Featuring Someone");

        await db.GetService<IMigrator>().MigrateAsync();

        Assert.Equal(["1|One", "2|Two"], await RowsAsync(db, SongsSelectTitles));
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
