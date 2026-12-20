using Moq;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.ReadModels;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Services;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

public class QueueServiceSongTests
{
    private const int EventId = 7;
    private readonly Mock<IQueueEntryRepository> _entries = new();
    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<ISongRepository> _songs = new();
    private readonly Mock<IQueueUndoService> _undo = new();
    private readonly QueueService _sut;
    private readonly Event _event = new() { Id = EventId, Name = "E", Status = EventStatus.Started, Venue = new Venue { Name = "V" } };
    private readonly List<QueueEntry> _all = [];

    public QueueServiceSongTests()
    {
        _events.Setup(r => r.GetByIdAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync(() => _event);
        _entries.Setup(r => r.GetByEventAsync(EventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _all.OrderBy(e => e.Position).ToList());
        _entries.Setup(r => r.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => _all.FirstOrDefault(e => e.Id == id));
        _entries.Setup(r => r.AddAsync(It.IsAny<QueueEntry>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((QueueEntry e, CancellationToken _) => { e.Id = 100 + _all.Count; _all.Add(e); return e; });
        _songs.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Song { Id = 5, Title = "Song" });
        _sut = new QueueService(PassthroughUnitOfWork.Over(_entries, _events, _songs), _undo.Object);
    }

    private QueueEntry Add(int id, int position, QueueEntryStatus status)
    {
        var e = new QueueEntry
        {
            Id = id, EventId = EventId, PersonId = id, Status = status, Position = position,
            Event = _event, Person = new Person { Id = id, FullName = $"P{id}" },
            PerformanceStartTime = status == QueueEntryStatus.Singing ? DateTime.UtcNow.AddMinutes(-1) : null,
        };
        _all.Add(e);
        return e;
    }

    // [AC] REQ-QUEUE-34: a Waiting entry can be linked to a song
    [Fact]
    public async Task SetSongAsync_Waiting_LinksSong()
    {
        var entry = Add(1, 0, QueueEntryStatus.Waiting);

        var (success, _) = await _sut.SetSongAsync(1, 5);

        Assert.True(success);
        Assert.Equal(5, entry.SongId);
    }

    // [AC] REQ-QUEUE-34: the Singing entry can be linked to a song
    [Fact]
    public async Task SetSongAsync_Singing_LinksSong()
    {
        var entry = Add(1, 0, QueueEntryStatus.Singing);

        var (success, _) = await _sut.SetSongAsync(1, 5);

        Assert.True(success);
        Assert.Equal(5, entry.SongId);
    }

    // [AC] REQ-QUEUE-34: a null song clears the link
    [Fact]
    public async Task SetSongAsync_Null_ClearsLink()
    {
        var entry = Add(1, 0, QueueEntryStatus.Waiting);
        entry.SongId = 5;

        var (success, _) = await _sut.SetSongAsync(1, null);

        Assert.True(success);
        Assert.Null(entry.SongId);
    }

    // [AC] REQ-QUEUE-34: an unknown song is refused and nothing changes
    [Fact]
    public async Task SetSongAsync_UnknownSong_Fails()
    {
        var entry = Add(1, 0, QueueEntryStatus.Waiting);

        var (success, message) = await _sut.SetSongAsync(1, 999);

        Assert.False(success);
        Assert.False(string.IsNullOrEmpty(message));
        Assert.Null(entry.SongId);
    }

    // [AC] REQ-QUEUE-38: a song change neither captures an undo unit nor clears the target
    [Fact]
    public async Task SetSongAsync_DoesNotCaptureUndo_NorClearTarget()
    {
        Add(1, 0, QueueEntryStatus.Waiting);

        await _sut.SetSongAsync(1, 5);

        _undo.Verify(u => u.Capture(It.IsAny<int>(), It.IsAny<UndoActionKind>(),
            It.IsAny<IReadOnlyList<QueueEntry>>(), It.IsAny<IReadOnlyList<int>>(), It.IsAny<bool>()), Times.Never);
        _undo.Verify(u => u.Clear(It.IsAny<int>()), Times.Never);
    }

    // [AC] REQ-QUEUE-34: a finished event refuses song changes
    [Fact]
    public async Task SetSongAsync_FinishedEvent_Fails()
    {
        var entry = Add(1, 0, QueueEntryStatus.Waiting);
        _event.Status = EventStatus.Finished;

        var (success, message) = await _sut.SetSongAsync(1, 5);

        Assert.False(success);
        Assert.Equal("The event is finished", message);
        Assert.Null(entry.SongId);
    }

    // [AC] REQ-QUEUE-36: the song stays on the Done entry; the next-round entry starts without a song
    [Fact]
    public async Task FinishedSinger_NextRoundEntry_HasNoSong_PreviousSongStaysOnDone()
    {
        var singing = Add(1, 0, QueueEntryStatus.Singing);
        singing.SongId = 5;

        await _sut.FinishSingerAsync(1);

        Assert.Equal(QueueEntryStatus.Done, singing.Status);
        Assert.Equal(5, singing.SongId);
        var next = _all.Single(e => e.Id != 1);
        Assert.Null(next.SongId);
    }

    // [AC] REQ-QUEUE-07a: a song can be set while the event is paused
    [Fact]
    public async Task SetSongAsync_Paused_Allowed()
    {
        var entry = Add(1, 0, QueueEntryStatus.Waiting);
        _event.Status = EventStatus.Paused;

        var (success, _) = await _sut.SetSongAsync(1, 5);

        Assert.True(success);
        Assert.Equal(5, entry.SongId);
    }
}
