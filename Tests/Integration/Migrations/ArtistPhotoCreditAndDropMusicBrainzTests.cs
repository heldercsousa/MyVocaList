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
    public async Task Up_ClearsMusicBrainzAndWebPicturesAndLeavesOtherProviders()
    {
        // [AC] REQ-WIKI-03: stored MusicBrainz identities are cleared in place; other providers are left alone
        // [AC] REQ-WIKI-16: song pictures stored as web addresses are cleared; uploaded pictures and artist pictures are kept
        var (db, migrator, target) = await MigratedToPreviousAsync();
        await InsertArtistAsync(db, 1, "Metallica", "MusicBrainz", "a1", "local:artists/1");
        await InsertArtistAsync(db, 2, "Slayer", null, null, "https://img/artist");
        await InsertArtistAsync(db, 3, "Queen", "Wikidata", "Q15920", null);
        await InsertSongAsync(db, 1, "Alpha", null, null, "https://img/s1");
        await InsertSongAsync(db, 2, "Two", null, null, "HTTP://img/s2");
        await InsertSongAsync(db, 3, "Three", null, null, "local:songs/3");
        await InsertSongAsync(db, 5, "One", "MusicBrainz", "s1", "local:songs/5");
        await InsertSongAsync(db, 9, "Orion", "musicbrainz", "s2", null);
        await InsertSongAsync(db, 20, "Other", "Other", "s1", null);
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO SongKaraokeUrls (SongId, VideoId, PlayCount, AddedAt) VALUES (5, 'abcdefghijk', 3, '2026-01-01 00:00:00')");

        await migrator.MigrateAsync(target);

        Assert.Equal(
            ["1|Metallica|null|null|local:artists/1", "2|Slayer|null|null|https://img/artist", "3|Queen|Wikidata|Q15920|null"],
            await QueryAsync(db, ArtistRows));
        Assert.Equal(
            [
                "1|Alpha|null|null|null",
                "2|Two|null|null|null",
                "3|Three|null|null|local:songs/3",
                "5|One|null|null|local:songs/5",
                "9|Orion|null|null|null",
                "20|Other|Other|s1|null",
            ],
            await QueryAsync(db, SongRows));
        Assert.Equal(["5|abcdefghijk|3"], await QueryAsync(db,
            "SELECT SongId || '|' || VideoId || '|' || PlayCount AS Value FROM SongKaraokeUrls"));
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var c in _contexts)
        {
            var connectionString = c.Database.GetConnectionString();
            await c.DisposeAsync();
            try { SqliteTestDatabase.Delete(connectionString); } catch { }
        }
    }
}
