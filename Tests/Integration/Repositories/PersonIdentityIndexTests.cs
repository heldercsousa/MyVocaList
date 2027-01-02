using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MyVocaList.Domain.Entity;
using MyVocaList.Infra;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.Repositories;

/// <summary>
/// BUG-088 database backstop. Real SQLite temp file via <see cref="TestDbContextFactory"/>, migrated to the
/// latest migration with <c>MigrateAsync</c>, because the identity index is an expression index that exists
/// only as migration SQL. Rows are inserted with raw SQL so the database itself, not the service, is under test.
/// </summary>
public class PersonIdentityIndexTests : IAsyncLifetime
{
    private AppDbContext _db = null!;

    public async Task InitializeAsync()
    {
        _db = TestDbContextFactory.Create();
        await _db.GetService<IMigrator>().MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await _db.DeleteTestDatabaseAsync();
        await _db.DisposeAsync();
    }

    // Literal SQL (test-controlled values): EF cannot map DBNull as a raw parameter.
    private Task InsertAsync(int id, string fullName, string? email, int? birthDay, int? birthMonth)
    {
        var mail = email is null ? "NULL" : $"'{email}'";
        var day = birthDay?.ToString() ?? "NULL";
        var month = birthMonth?.ToString() ?? "NULL";
        return _db.Database.ExecuteSqlRawAsync(
            $"INSERT INTO People (Id, FullName, Email, BirthDay, BirthMonth, Participations, Absences) VALUES ({id}, '{fullName}', {mail}, {day}, {month}, 0, 0)");
    }

    // [AC] REQ-DUP-04: the same identity (name case and accent insensitive, same email or both null, same birthday) is rejected by the database.
    // The first insert must succeed, so the name-only row (no email, no birthday) is accepted when no namesake exists (REQ-DUP-12).
    // The rejection also proves the IX_Persons_Identity expression index exists after MigrateAsync.
    [Theory]
    [InlineData("João Silva", null, 15, 3, "JOAO SILVA", null, 15, 3)]
    [InlineData("Ana Lima", "ANA@example.com", 1, 2, "Ana Lima", "ana@example.com", 1, 2)]
    [InlineData("Lia Costa", null, null, null, "LIA COSTA", null, null, null)]
    public async Task IdentityIndex_SameIdentityDifferentNameCaseOrAccentOrEmailCase_IsRejected(
        string firstName, string? firstEmail, int? firstDay, int? firstMonth,
        string secondName, string? secondEmail, int? secondDay, int? secondMonth)
    {
        await InsertAsync(1, firstName, firstEmail, firstDay, firstMonth);

        await Assert.ThrowsAnyAsync<Exception>(() => InsertAsync(2, secondName, secondEmail, secondDay, secondMonth));
    }

    // [AC] REQ-DUP-04: same name with a different email is a different identity and is allowed
    [Fact]
    public async Task IdentityIndex_SameNameDifferentEmail_IsAllowed()
    {
        await InsertAsync(1, "John Doe", "a@example.com", 15, 3);

        await InsertAsync(2, "John Doe", "b@example.com", 15, 3);

        Assert.Equal(2, await _db.Set<Person>().CountAsync());
    }
}
