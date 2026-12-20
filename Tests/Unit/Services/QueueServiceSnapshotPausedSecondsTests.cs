using Moq;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Services;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

public class QueueServiceSnapshotPausedSecondsTests
{
    private const int EventId = 7;
    private static readonly DateTime Now = new(2026, 12, 20, 22, 0, 0, DateTimeKind.Utc);

    // [AC] REQ-QUEUE-08: paused time of the Singing entry is exposed so its timer can exclude it
    [Fact]
    public async Task Snapshot_NowSinging_CarriesPerformancePausedSeconds()
    {
        var ev = new Event { Id = EventId, Name = "E", Status = EventStatus.Started, Venue = new Venue { Name = "V" }, ActualStartTime = Now.AddMinutes(-60) };
        var entry = new QueueEntry
        {
            Id = 1, EventId = EventId, PersonId = 1, Status = QueueEntryStatus.Singing, Position = 0, Round = 1,
            Event = ev, Person = new Person { Id = 1, FullName = "P1" },
            PerformanceStartTime = Now.AddMinutes(-3), PerformancePausedSeconds = 45,
        };
        var entries = new Mock<IQueueEntryRepository>();
        var events = new Mock<IEventRepository>();
        events.Setup(r => r.GetByIdAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        entries.Setup(r => r.GetByEventAsync(EventId, It.IsAny<CancellationToken>())).ReturnsAsync([entry]);
        var sut = new QueueService(PassthroughUnitOfWork.Over(entries, events), new Mock<IQueueUndoService>().Object, new QueueEstimateService());

        var snapshot = await sut.GetSnapshotAsync(EventId, Now);

        Assert.Equal(45, snapshot.NowSinging!.PausedSeconds);
    }
}
