using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.ReadModels;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Infra.Repository;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Domain.UnitOfWork;
using MyVocaList.Services;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.UnitOfWork;

/// <summary>Real SQLite, real services: Undo restores the exact pre-action state (REQ-QUEUE-39).</summary>
public class QueueUndoRoundTripTests : IAsyncLifetime
{
    private UnitOfWorkTestHost _host = null!;
    private QueueUndoService _undo = null!;
    private QueueService _queue = null!;
    private int _eventId;
    private int _nextPerson;

    public async Task InitializeAsync()
    {
        // The queue repositories are registered by T-040; this harness wires only what the services under test resolve.
        _host = UnitOfWorkTestHost.Create(s =>
        {
            s.AddScoped<IQueueEntryRepository, QueueEntryRepository>();
            s.AddScoped<IEventRepository, EventRepository>();
        });
        var venue = new Venue { Name = "V" };
        _host.Db.Add(venue);
        await _host.Db.SaveChangesAsync();
        var ev = new Event
        {
            Name = "Night", VenueId = venue.Id, Venue = null!, Status = EventStatus.Started,
            CreatedAt = DateTime.UtcNow, ModifiedAt = DateTime.UtcNow,
        };
        _host.Db.Entry(ev).State = EntityState.Added;
        await _host.Db.SaveChangesAsync();
        _eventId = ev.Id;
        _host.Db.ChangeTracker.Clear();

        _undo = new QueueUndoService(_host.Resolve<IServiceScopeFactory>());
        _queue = new QueueService(_host.Resolve<IUnitOfWork>(), _undo);
    }

    public async Task DisposeAsync() => await _host.DisposeAsync();

    private async Task<int> SeedAsync(QueueEntryStatus status, int position, bool ready = false)
    {
        var person = new Person { FullName = $"Person {++_nextPerson}" };
        _host.Db.Add(person);
        await _host.Db.SaveChangesAsync();
        var entry = new QueueEntry
        {
            EventId = _eventId, PersonId = person.Id, Position = position, Status = status, IsReady = ready,
            Round = 1, Event = null!, Person = null!, CreatedAt = DateTime.UtcNow, ModifiedAt = DateTime.UtcNow,
            PerformanceStartTime = status == QueueEntryStatus.Singing ? DateTime.UtcNow.AddSeconds(-90) : null,
        };
        _host.Db.Entry(entry).State = EntityState.Added;
        await _host.Db.SaveChangesAsync();
        _host.Db.ChangeTracker.Clear();
        return entry.Id;
    }

    private async Task<List<string>> RowsAsync()
    {
        var all = await _host.Db.QueueEntries.AsNoTracking().OrderBy(e => e.Id).ToListAsync();
        return all.Select(e =>
            $"{e.Id}|{e.PersonId}|{e.Position}|{e.Status}|{e.IsReady}|{e.Round}|{e.PerformanceStartTime:O}|" +
            $"{e.PerformanceEndTime:O}|{e.PerformancePausedSeconds}|{e.PerformanceDurationSeconds}").ToList();
    }

    // [AC] REQ-QUEUE-39: Undo of a Finish restores Singing with the timer, deletes the appended entry and reverts the promotion
    [Fact]
    public async Task UndoFinish_RestoresSingingTimerAndDeletesAppendedEntry_AndRevertsPromotion()
    {
        var singer = await SeedAsync(QueueEntryStatus.Singing, 0);
        await SeedAsync(QueueEntryStatus.Waiting, 0, ready: true);
        await SeedAsync(QueueEntryStatus.Waiting, 1);
        var before = await RowsAsync();

        var (_, _, result) = await _queue.FinishSingerAsync(singer);
        Assert.NotEqual(before.Count, (await RowsAsync()).Count);
        Assert.Equal(PromotionOutcome.Promoted, result!.Outcome);

        var (success, _) = await _undo.UndoAsync(_eventId);

        Assert.True(success);
        Assert.Equal(before, await RowsAsync());
        Assert.False(_undo.CanUndo(_eventId));
    }

    // [AC] REQ-QUEUE-39: Undo of an Absent of the Now Singing entry restores Singing and the promoted entry back to Waiting
    [Fact]
    public async Task UndoAbsentOfSinging_RestoresSingingAndPromotedBackToWaiting()
    {
        var singer = await SeedAsync(QueueEntryStatus.Singing, 0);
        await SeedAsync(QueueEntryStatus.Waiting, 0, ready: true);
        await SeedAsync(QueueEntryStatus.Waiting, 1);
        var before = await RowsAsync();

        await _queue.MarkAbsentAsync(singer);
        var (success, _) = await _undo.UndoAsync(_eventId);

        Assert.True(success);
        Assert.Equal(before, await RowsAsync());
    }

    // [AC] REQ-QUEUE-39: Undo of a move restores positions and Ready flags
    [Fact]
    public async Task UndoMove_RestoresPositionsAndReady()
    {
        await SeedAsync(QueueEntryStatus.Waiting, 0);
        await SeedAsync(QueueEntryStatus.Waiting, 1);
        var third = await SeedAsync(QueueEntryStatus.Waiting, 2, ready: true);
        var before = await RowsAsync();

        await _queue.MoveAsync(third, 0);
        Assert.NotEqual(before, await RowsAsync());
        var (success, _) = await _undo.UndoAsync(_eventId);

        Assert.True(success);
        Assert.Equal(before, await RowsAsync());
    }

    // [AC] REQ-QUEUE-39: Undo of a Remove restores the entry to Waiting at its position
    [Fact]
    public async Task UndoRemove_RestoresWaiting()
    {
        await SeedAsync(QueueEntryStatus.Waiting, 0);
        var middle = await SeedAsync(QueueEntryStatus.Waiting, 1, ready: true);
        await SeedAsync(QueueEntryStatus.Waiting, 2);
        var before = await RowsAsync();

        await _queue.RemoveAsync(middle);
        var (success, _) = await _undo.UndoAsync(_eventId);

        Assert.True(success);
        Assert.Equal(before, await RowsAsync());
    }

    // [AC] REQ-QUEUE-39, REQ-QUEUE-55: Undo of an Add deletes the entry and closes the gap; the Person created by the Add remains
    [Fact]
    public async Task UndoAdd_DeletesEntryClosesGap_PersonRemains()
    {
        await SeedAsync(QueueEntryStatus.Waiting, 0);
        await SeedAsync(QueueEntryStatus.Waiting, 1);
        var before = await RowsAsync();

        var (added, _, entry) = await _queue.AddNewSingerAsync(_eventId, "Brand New Singer");
        Assert.True(added);
        var (success, _) = await _undo.UndoAsync(_eventId);

        Assert.True(success);
        Assert.Equal(before, await RowsAsync());
        Assert.True(await _host.Db.People.AsNoTracking().AnyAsync(p => p.Id == entry!.PersonId));
    }

    // [AC] REQ-QUEUE-39: after an undone Add the same person can be added again with the same round (no round gap)
    [Fact]
    public async Task UndoAdd_ThenAddSamePerson_RoundReused()
    {
        var (_, _, first) = await _queue.AddNewSingerAsync(_eventId, "Round Reuse");
        await _undo.UndoAsync(_eventId);

        var (success, _, second) = await _queue.AddSingerAsync(_eventId, first!.PersonId);

        Assert.True(success);
        Assert.Equal(first.Round, second!.Round);
        Assert.Equal(1, second.Round);
    }

    // [AC] REQ-QUEUE-38a: Finish then Move-to-end of Next 3 (extendsPrevious true) is one undo unit
    [Fact]
    public async Task FinishThenMoveToEndOfNext3_ExtendsPreviousTrue_IsOneUndoUnit()
    {
        var singer = await SeedAsync(QueueEntryStatus.Singing, 0);
        var next = await SeedAsync(QueueEntryStatus.Waiting, 0);
        await SeedAsync(QueueEntryStatus.Waiting, 1);
        await SeedAsync(QueueEntryStatus.Waiting, 2);
        var before = await RowsAsync();

        var (_, _, finish) = await _queue.FinishSingerAsync(singer);
        Assert.Equal(PromotionOutcome.NeedsReadyDecision, finish!.Outcome);
        await _queue.MoveToEndOfNext3Async(next, extendsPrevious: true);
        Assert.NotEqual(before, await RowsAsync());

        var (success, _) = await _undo.UndoAsync(_eventId);

        Assert.True(success);
        Assert.Equal(before, await RowsAsync());
        Assert.False(_undo.CanUndo(_eventId));
    }

    // [AC] REQ-QUEUE-38b: Finish then "Start now" is one undo unit; the started entry returns to Waiting, not Ready
    [Fact]
    public async Task FinishThenStartNotReady_OneUndoRevertsBoth()
    {
        var singer = await SeedAsync(QueueEntryStatus.Singing, 0);
        var next = await SeedAsync(QueueEntryStatus.Waiting, 0);
        await SeedAsync(QueueEntryStatus.Waiting, 1);
        var before = await RowsAsync();

        await _queue.FinishSingerAsync(singer);
        var (_, _, start) = await _queue.StartNotReadyAsync(next, extendsPrevious: true);
        Assert.Equal(PromotionOutcome.Promoted, start!.Outcome);
        var (success, _) = await _undo.UndoAsync(_eventId);

        Assert.True(success);
        Assert.Equal(before, await RowsAsync());
        Assert.False(_undo.CanUndo(_eventId));
    }

    // [AC] REQ-QUEUE-38b: Absent of the Now Singing entry then "Start now" is one undo unit
    [Fact]
    public async Task AbsentThenStartNotReady_OneUndoRevertsBoth()
    {
        var singer = await SeedAsync(QueueEntryStatus.Singing, 0);
        var next = await SeedAsync(QueueEntryStatus.Waiting, 0);
        await SeedAsync(QueueEntryStatus.Waiting, 1);
        var before = await RowsAsync();

        await _queue.MarkAbsentAsync(singer);
        var (_, _, start) = await _queue.StartNotReadyAsync(next, extendsPrevious: true);
        Assert.Equal(PromotionOutcome.Promoted, start!.Outcome);
        var (success, _) = await _undo.UndoAsync(_eventId);

        Assert.True(success);
        Assert.Equal(before, await RowsAsync());
    }

    // [AC] REQ-QUEUE-38b: Finish, move and "Start now" revert as one unit
    [Fact]
    public async Task FinishMoveThenStartNotReady_OneUndoRevertsAll()
    {
        var singer = await SeedAsync(QueueEntryStatus.Singing, 0);
        var first = await SeedAsync(QueueEntryStatus.Waiting, 0);
        var second = await SeedAsync(QueueEntryStatus.Waiting, 1);
        await SeedAsync(QueueEntryStatus.Waiting, 2);
        var before = await RowsAsync();

        await _queue.FinishSingerAsync(singer);
        await _queue.MoveToEndOfNext3Async(first, extendsPrevious: true);
        var (_, _, start) = await _queue.StartNotReadyAsync(second, extendsPrevious: true);
        Assert.Equal(PromotionOutcome.Promoted, start!.Outcome);
        var (success, _) = await _undo.UndoAsync(_eventId);

        Assert.True(success);
        Assert.Equal(before, await RowsAsync());
    }

    // [AC] REQ-QUEUE-38b: "Start now" from the main button is a manual promotion and clears the undo target
    [Fact]
    public async Task StartNotReady_FromMainButton_ClearsUndoTarget()
    {
        var first = await SeedAsync(QueueEntryStatus.Waiting, 0);
        await SeedAsync(QueueEntryStatus.Waiting, 1);
        await _queue.MoveAsync(first, 1);
        await _queue.MoveAsync(first, 0);
        Assert.True(_undo.CanUndo(_eventId));

        var (_, _, start) = await _queue.StartNotReadyAsync(first);

        Assert.Equal(PromotionOutcome.Promoted, start!.Outcome);
        Assert.False(_undo.CanUndo(_eventId));
    }

    // [AC] REQ-QUEUE-39: Undo of a move does not overwrite a song set on the moved entry afterwards
    [Fact]
    public async Task UndoMove_AfterSongChangeOnMovedEntry_KeepsNewSong()
    {
        await SeedAsync(QueueEntryStatus.Waiting, 0);
        var moved = await SeedAsync(QueueEntryStatus.Waiting, 1);
        var artist = new Artist { Name = "Art" };
        _host.Db.Add(artist);
        await _host.Db.SaveChangesAsync();
        var song = new Song { Title = "Tune", ArtistId = artist.Id };
        _host.Db.Add(song);
        await _host.Db.SaveChangesAsync();
        _host.Db.ChangeTracker.Clear();

        await _queue.MoveAsync(moved, 0);
        await _queue.SetSongAsync(moved, song.Id);
        var (success, _) = await _undo.UndoAsync(_eventId);

        var row = await _host.Db.QueueEntries.AsNoTracking().SingleAsync(e => e.Id == moved);
        Assert.True(success);
        Assert.Equal(1, row.Position);
        Assert.Equal(song.Id, row.SongId);
    }

    // [AC] REQ-QUEUE-38: Undo after a manual promotion is refused and the Singing entry survives
    [Fact]
    public async Task AddSinger_ThenPromoteNext_ThenUndo_IsRefused_AndSingingEntryRemains()
    {
        var person = new Person { FullName = "Solo" };
        _host.Db.Add(person);
        await _host.Db.SaveChangesAsync();
        _host.Db.ChangeTracker.Clear();

        var (_, _, added) = await _queue.AddSingerAsync(_eventId, person.Id);
        await _queue.SetReadyAsync(added!.Id, true);
        await _queue.PromoteNextAsync(_eventId);
        var (success, _) = await _undo.UndoAsync(_eventId);

        var row = await _host.Db.QueueEntries.AsNoTracking().SingleAsync(e => e.Id == added.Id);
        Assert.False(success);
        Assert.Equal(QueueEntryStatus.Singing, row.Status);
    }
}
