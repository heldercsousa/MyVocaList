using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MyVocaList.Infra;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Migrations;

/// <summary>
/// Migration tests for <c>ClearDeezerProvenance</c> (music-sourcing change, migration section). Rows are edited in place:
/// ids, titles, lyrics and karaoke links survive. Real SQLite temp file, never the in-memory provider.
/// </summary>
public class ClearDeezerProvenanceTests : IAsyncDisposable
{
    private const string MigrationName = "ClearDeezerProvenance";
    private const string ts = "'2026-01-01 00:00:00'";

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

    private static async Task SeedAsync(AppDbContext db, string songProvider, string artistProvider)
    {
        await db.Database.ExecuteSqlRawAsync(
            $"INSERT INTO Artists (Id, Name, ExternalProvider, ExternalId, ImageUrl, CreatedAt, UpdatedAt) VALUES (1, 'Metallica', '{artistProvider}', 'a1', 'https://img/a', {ts}, {ts})");
        await db.Database.ExecuteSqlRawAsync(
            $"INSERT INTO Songs (Id, ArtistId, Title, ExternalProvider, ExternalId, ImageUrl, Lyrics, CreatedAt, UpdatedAt) VALUES (1, 1, 'One', '{songProvider}', 's1', 'https://img/s', 'My lyrics', {ts}, {ts})");
        await db.Database.ExecuteSqlRawAsync(
            $"INSERT INTO SongKaraokeUrls (SongId, VideoId, PlayCount, AddedAt) VALUES (1, 'abcdefghijk', 3, {ts})");
    }

    [Fact]
    public async Task Migrate_ClearsDeezerProvenanceInPlace_KeepsKaraokeLinks_LeavesOtherProviders()
    {
        // [AC] REQ-MSRC-01: Deezer provenance is cleared in place; the row keeps id, title and lyrics
        // [AC] REQ-MSRC-01: rows are never recreated, so dependent rows (karaoke links, play counts) survive
        // [AC] REQ-MSRC-01: non-Deezer provenance (MusicBrainz) is left untouched
        var (db, migrator, target) = await MigratedToPreviousAsync();
        await SeedAsync(db, "Deezer", "deezer");
        await db.Database.ExecuteSqlRawAsync(
            $"INSERT INTO Artists (Id, Name, ExternalProvider, ExternalId, ImageUrl, CreatedAt, UpdatedAt) VALUES (2, 'Muse', 'Deezer', 'd2', NULL, {ts}, {ts})");
        await db.Database.ExecuteSqlRawAsync(
            $"INSERT INTO Songs (Id, ArtistId, Title, ExternalProvider, ExternalId, ImageUrl, Lyrics, CreatedAt, UpdatedAt) VALUES (2, 1, 'Two', 'MusicBrainz', 's2', 'https://img/s', 'Other lyrics', {ts}, {ts})");

        await migrator.MigrateAsync(target);

        var songs = await db.Database.SqlQueryRaw<string>(
            "SELECT Id || '|' || Title || '|' || Lyrics || '|' || IFNULL(ExternalProvider,'null') || '|' || IFNULL(ExternalId,'null') || '|' || IFNULL(ImageUrl,'null') AS Value FROM Songs ORDER BY Id").ToListAsync();
        var artists = await db.Database.SqlQueryRaw<string>(
            "SELECT Id || '|' || Name || '|' || IFNULL(ExternalProvider,'null') || '|' || IFNULL(ExternalId,'null') || '|' || IFNULL(ImageUrl,'null') AS Value FROM Artists ORDER BY Id").ToListAsync();
        var link = await db.Database.SqlQueryRaw<string>(
            "SELECT SongId || '|' || VideoId || '|' || PlayCount AS Value FROM SongKaraokeUrls").SingleAsync();
        Assert.Equal(["1|One|My lyrics|null|null|null", "2|Two|Other lyrics|MusicBrainz|s2|https://img/s"], songs);
        Assert.Equal(["1|Metallica|null|null|null", "2|Muse|null|null|null"], artists);
        Assert.Equal("1|abcdefghijk|3", link);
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
