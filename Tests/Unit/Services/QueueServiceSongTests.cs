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

    // [AC] REQ-QUEUE-34: a Waiting or Singing entry links to a song, a null song clears the link
    [Theory]
    [InlineData(QueueEntryStatus.Waiting, 5)]
    [InlineData(QueueEntryStatus.Singing, 5)]
    [InlineData(QueueEntryStatus.Waiting, null)]
    public async Task SetSongAsync_LinksOrClearsSong_OnOpenEntry(QueueEntryStatus status, int? songId)
    {
        var entry = Add(1, 0, status);
        if (songId is null) entry.SongId = 5;

        var (success, _) = await _sut.SetSongAsync(1, songId);

        Assert.True(success);
        Assert.Equal(songId, entry.SongId);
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
