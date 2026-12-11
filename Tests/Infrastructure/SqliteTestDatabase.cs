using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MyVocaList.Tests.Infrastructure;

/// <summary>
/// Teardown for file-based SQLite test databases. Releases the pooled connections of ONE database only.
/// Never use <c>SqliteConnection.ClearAllPools()</c> or <c>EnsureDeleted()</c> (which calls it) in tests:
/// both dispose native handles that test classes running in parallel are still using.
/// </summary>
internal static class SqliteTestDatabase
{
    /// <summary>Closes the context's connection, releases its pool and deletes its database file.</summary>
    public static async Task DeleteTestDatabaseAsync(this DbContext db)
    {
        var connectionString = db.Database.GetConnectionString();
        await db.Database.CloseConnectionAsync();
        Delete(connectionString);
    }

    /// <summary>Releases the pool of this connection string and deletes the database file.</summary>
    public static void Delete(string connectionString)
    {
        using var connection = new SqliteConnection(connectionString);
        SqliteConnection.ClearPool(connection);
        File.Delete(connection.DataSource);
    }
}
