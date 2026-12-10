using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MyVocaList.Infra;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Migrations;

/// <summary>
/// Migration tests for <c>ArtistPhotoCreditAndDropMusicBrainz</c>. Rows are edited in place and the search triggers
/// survive. Real SQLite temp file, never the in-memory provider.
/// </summary>
public class ArtistPhotoCreditAndDropMusicBrainzTests : IAsyncDisposable
{
    private const string MigrationName = "ArtistPhotoCreditAndDropMusicBrainz";
    private const string Ts = "'2026-01-01 00:00:00'";

    private const string SongRows =
        "SELECT Id || '|' || Title || '|' || IFNULL(ExternalProvider,'null') || '|' || IFNULL(ExternalId,'null') || '|' || IFNULL(ImageUrl,'null') AS Value FROM Songs ORDER BY Id";

    private const string ArtistRows =
        "SELECT Id || '|' || Name || '|' || IFNULL(ExternalProvider,'null') || '|' || IFNULL(ExternalId,'null') || '|' || IFNULL(ImageUrl,'null') AS Value FROM Artists ORDER BY Id";

    private readonly List<AppDbContext> _contexts = [];

    private async Task<(AppDbContext Db, IMigrator Migrator, string Target)> MigratedToPreviousAsync()
    {
        var db = TestDbContextFactory.Create();
        _contexts.Add(db);
        var migrations = db.Database.GetMigrations().ToList();
        var index = migrations.FindIndex(m => m.EndsWith("_" + MigrationName, StringComparison.Ordinal));
        if (index < 1)
            throw new InvalidOperationException($"Migration '{MigrationName}' not found (or has no predecessor).");
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync(migrations[index - 1]);
        return (db, migrator, migrations[index]);
    }

    private static string Sql(string? value) => value is null ? "NULL" : $"'{value}'";

    private static Task InsertArtistAsync(AppDbContext db, int id, string name, string? provider, string? externalId, string? image)
    {
        var sql = $"INSERT INTO Artists (Id, Name, ExternalProvider, ExternalId, ImageUrl, CreatedAt, UpdatedAt) VALUES ({id}, '{name}', {Sql(provider)}, {Sql(externalId)}, {Sql(image)}, {Ts}, {Ts})";
        return db.Database.ExecuteSqlRawAsync(sql);
    }

    private static Task InsertSongAsync(AppDbContext db, int id, string title, string? provider, string? externalId, string? image)
    {
        var sql = $"INSERT INTO Songs (Id, ArtistId, Title, ExternalProvider, ExternalId, ImageUrl, CreatedAt, UpdatedAt) VALUES ({id}, 1, '{title}', {Sql(provider)}, {Sql(externalId)}, {Sql(image)}, {Ts}, {Ts})";
        return db.Database.ExecuteSqlRawAsync(sql);
    }

    private static Task<List<string>> QueryAsync(AppDbContext db, string sql) =>
        db.Database.SqlQueryRaw<string>(sql).ToListAsync();

    [Fact]
    public async Task Up_ClearsMusicBrainzIdentity_KeepsRowsNamesLinks()
    {
        // [AC] REQ-WIKI-03: stored MusicBrainz identities are cleared in place; no row is deleted or recreated
        var (db, migrator, target) = await MigratedToPreviousAsync();
        await InsertArtistAsync(db, 1, "Metallica", "MusicBrainz", "a1", "local:artists/1");
        await InsertSongAsync(db, 5, "One", "MusicBrainz", "s1", "local:songs/5");
        await InsertSongAsync(db, 9, "Orion", "musicbrainz", "s2", null);
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO SongKaraokeUrls (SongId, VideoId, PlayCount, AddedAt) VALUES (5, 'abcdefghijk', 3, '2026-01-01 00:00:00')");

        await migrator.MigrateAsync(target);

        Assert.Equal(["1|Metallica|null|null|local:artists/1"], await QueryAsync(db, ArtistRows));
        Assert.Equal(["5|One|null|null|local:songs/5", "9|Orion|null|null|null"], await QueryAsync(db, SongRows));
        Assert.Equal(["5|abcdefghijk|3"], await QueryAsync(db,
            "SELECT SongId || '|' || VideoId || '|' || PlayCount AS Value FROM SongKaraokeUrls"));
    }

    [Fact]
    public async Task Up_ClearsWebSongPictures_KeepsUploadsAndArtistPictures()
    {
        // [AC] REQ-WIKI-16: song pictures stored as web addresses are cleared; uploaded pictures are kept
        var (db, migrator, target) = await MigratedToPreviousAsync();
        await InsertArtistAsync(db, 1, "Metallica", null, null, "https://img/artist");
        await InsertSongAsync(db, 1, "One", null, null, "https://img/s1");
        await InsertSongAsync(db, 2, "Two", null, null, "HTTP://img/s2");
        await InsertSongAsync(db, 3, "Three", null, null, "local:songs/3");

        await migrator.MigrateAsync(target);

        Assert.Equal(
            ["1|One|null|null|null", "2|Two|null|null|null", "3|Three|null|null|local:songs/3"],
            await QueryAsync(db, SongRows));
        Assert.Equal(["1|Metallica|null|null|https://img/artist"], await QueryAsync(db, ArtistRows));
    }

    [Fact]
    public async Task Up_LeavesOtherProviders()
    {
        // [AC] REQ-WIKI-03: only MusicBrainz identities are cleared
        var (db, migrator, target) = await MigratedToPreviousAsync();
        await InsertArtistAsync(db, 1, "Metallica", "Wikidata", "Q15920", null);
        await InsertSongAsync(db, 1, "One", "Other", "s1", null);

        await migrator.MigrateAsync(target);

        Assert.Equal(["1|Metallica|Wikidata|Q15920|null"], await QueryAsync(db, ArtistRows));
        Assert.Equal(["1|One|Other|s1|null"], await QueryAsync(db, SongRows));
    }

    [Fact]
    public async Task Up_DropsReleaseMbid()
    {
        // [AC] REQ-WIKI-03: stored release IDs are cleared
        var (db, migrator, target) = await MigratedToPreviousAsync();

        await migrator.MigrateAsync(target);

        Assert.DoesNotContain("ReleaseMbid", await QueryAsync(db, "SELECT name AS Value FROM pragma_table_info('Songs')"));
    }

    [Fact]
    public async Task Up_KeepsSongSearchTriggers()
    {
        // [AC] REQ-WIKI-03: songs and artists stay searchable after the migration
        var (db, migrator, target) = await MigratedToPreviousAsync();
        await InsertArtistAsync(db, 1, "Metallica", "MusicBrainz", "a1", null);
        await InsertSongAsync(db, 1, "Orion", "MusicBrainz", "s1", "https://img/s1");
        const string triggers = "SELECT name AS Value FROM sqlite_master WHERE type = 'trigger' ORDER BY name";
        var before = await QueryAsync(db, triggers);

        await migrator.MigrateAsync(target);

        Assert.Equal(7, before.Count);
        Assert.Equal(before, await QueryAsync(db, triggers));
        await InsertSongAsync(db, 2, "Battery", null, null, null);
        await db.Database.ExecuteSqlRawAsync("UPDATE Songs SET Title = 'Fuel' WHERE Id = 1");
        await db.Database.ExecuteSqlRawAsync("UPDATE Artists SET Name = 'Megadeth' WHERE Id = 1");
        Assert.Equal(["Fuel|Megadeth"], await QueryAsync(db,
            "SELECT title || '|' || artist AS Value FROM SongSearch WHERE SongSearch MATCH 'Fuel'"));
        Assert.Equal(["Battery|Megadeth"], await QueryAsync(db,
            "SELECT title || '|' || artist AS Value FROM SongSearch WHERE SongSearch MATCH 'Battery'"));
        Assert.Equal(["Megadeth"], await QueryAsync(db,
            "SELECT name AS Value FROM ArtistSearch WHERE ArtistSearch MATCH 'Megadeth'"));
    }

    [Fact]
    public async Task Up_AddsPhotoColumnsWithDefaults()
    {
        // [AC] REQ-WIKI-08: existing artists start with no stored credit or licence link, and no removed-photo mark
        var (db, migrator, target) = await MigratedToPreviousAsync();
        await InsertArtistAsync(db, 1, "Metallica", null, null, null);

        await migrator.MigrateAsync(target);

        Assert.Equal(["null|null|0"], await QueryAsync(db,
            "SELECT IFNULL(PhotoCredit,'null') || '|' || IFNULL(PhotoLicenseUrl,'null') || '|' || PhotoDeclined AS Value FROM Artists"));
    }

    [Fact]
    public async Task Down_KeepsSongSearchTriggers()
    {
        // [AC] REQ-WIKI-03: rolling back keeps rows and search triggers (neither table is rebuilt)
        var (db, migrator, target) = await MigratedToPreviousAsync();
        var previous = db.Database.GetMigrations().TakeWhile(m => m != target).Last();
        const string triggers = "SELECT name AS Value FROM sqlite_master WHERE type = 'trigger' ORDER BY name";
        await InsertArtistAsync(db, 1, "Metallica", null, null, null);
        await InsertSongAsync(db, 1, "Orion", null, null, null);
        var before = await QueryAsync(db, triggers);
        await migrator.MigrateAsync(target);

        await migrator.MigrateAsync(previous);

        Assert.Equal(before, await QueryAsync(db, triggers));
        Assert.Equal(["1|Orion|null|null|null"], await QueryAsync(db, SongRows));
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var c in _contexts)
        {
            var path = c.Database.GetDbConnection().DataSource;
            await c.DisposeAsync();
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { File.Delete(path); } catch { }
        }
    }
}
