using Microsoft.EntityFrameworkCore;
using MyVocaList.Contracts.Enums;
using MyVocaList.Infra;
using MyVocaList.Tests.Infrastructure;
using QEntry = MyVocaList.Domain.Entities.QueueEntry;
using QEvent = MyVocaList.Domain.Entities.Event;

namespace MyVocaList.Tests.Integration.Repositories;

public class QueueModelConfigurationTests : IAsyncLifetime
{
    private AppDbContext _db = null!;
    public Task InitializeAsync() { _db = TestDbContextFactory.Create(); return Task.CompletedTask; }
    public async Task DisposeAsync() { await _db.DeleteTestDatabaseAsync(); await _db.DisposeAsync(); }

    private Microsoft.EntityFrameworkCore.Metadata.IEntityType Entry => _db.Model.FindEntityType(typeof(QEntry))!;

    private DeleteBehavior Fk(string principal) =>
        Entry.GetForeignKeys().Single(f => f.PrincipalEntityType.ClrType.Name == principal).DeleteBehavior;

    [Fact]
    public void QueueEntry_EventFk_IsRestrict()
    {
        // [AC] REQ-QUEUE-56: deleting an event with entries is rejected
        Assert.Equal(DeleteBehavior.Restrict, Fk("Event"));
    }

    [Fact]
    public void QueueEntry_PersonFk_IsRestrict()
    {
        // [AC] REQ-QUEUE-52: deleting a person with entries is rejected
        Assert.Equal(DeleteBehavior.Restrict, Fk("Person"));
    }

    [Fact]
    public void QueueEntry_SongFk_IsSetNull()
    {
        // [AC] REQ-QUEUE-56: song FK stays SetNull
        Assert.Equal(DeleteBehavior.SetNull, Fk("Song"));
    }

    [Fact]
    public void QueueEntry_HasUniqueIndexOnEventPersonRound()
    {
        // [AC] REQ-QUEUE-53: one entry per person per round
        var ix = Entry.GetIndexes().Single(i => i.Properties.Select(p => p.Name).SequenceEqual(["EventId", "PersonId", "Round"]));
        Assert.True(ix.IsUnique);
    }

    [Fact]
    public void QueueEntry_ActiveUniqueIndex_FilterCoversWaitingAndSinging()
    {
        // [AC] REQ-QUEUE-27a: one active entry per person per event
        var ix = Entry.GetIndexes().Single(i => i.GetDatabaseName() == "IX_QueueEntries_UniquePersonPerEvent");
        Assert.True(ix.IsUnique);
        Assert.Equal("[Status] IN (0, 1)", ix.GetFilter());
        Assert.Equal(0, (int)QueueEntryStatus.Waiting);
        Assert.Equal(1, (int)QueueEntryStatus.Singing);
    }

    [Fact]
    public void Event_Mode_IsStoredAsInteger_DefaultMechanical()
    {
        // [AC] REQ-QUEUE-50: Mode is an integer column defaulting to MechanicalKaraoke
        var p = _db.Model.FindEntityType(typeof(QEvent))!.FindProperty("Mode")!;
        Assert.Null(p.GetValueConverter());
        Assert.Equal(typeof(QueueMode), p.ClrType);
        Assert.Equal(QueueMode.MechanicalKaraoke, p.GetDefaultValue());
    }
}
