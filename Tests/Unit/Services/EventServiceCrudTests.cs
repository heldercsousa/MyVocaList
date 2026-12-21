using Microsoft.Extensions.Logging.Abstractions;
using MyVocaList.Contracts.DTOs.List;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Services;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

public class EventServiceCrudTests
{
    private static readonly DateTime Start = new(2026, 12, 20, 20, 0, 0);

    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<IQueueEntryRepository> _entries = new();
    private readonly Mock<IVenueRepository> _venues = new();
    private readonly EventService _sut;

    public EventServiceCrudTests()
    {
        _venues.Setup(v => v.GetByIdAsync(1)).ReturnsAsync(new Venue { Name = "Bar" });
        _events.Setup(e => e.AddAsync(It.IsAny<Event>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Event e, CancellationToken _) => e);
        _sut = new EventService(_events.Object, _entries.Object, _venues.Object, PassthroughUnitOfWork.Over(_events, _entries, _venues), NullLogger<EventService>.Instance);
    }

    private static EventInput Input(string name = "Friday Night", int venueId = 1, DateTime? end = null,
        QueueMode mode = QueueMode.Bandoke)
        => new(name, venueId, Start, end ?? Start.AddHours(4), mode);

    private static Event Existing(EventStatus status) => new() { Id = 5, Name = "Old", Status = status, Venue = null! };

    private void GivenEvent(EventStatus status)
        => _events.Setup(e => e.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(Existing(status));

    private void VerifyNothingChanged()
    {
        _events.Verify(e => e.DeleteAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        _events.Verify(e => e.AddAsync(It.IsAny<Event>(), It.IsAny<CancellationToken>()), Times.Never);
        _events.Verify(e => e.UpdateAsync(It.IsAny<Event>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_Valid_CreatesCreatedEventWithMode()
    {
        // [AC] REQ-QUEUE-02: valid save creates the event with status Created and the chosen mode
        var (success, _, entity) = await _sut.CreateAsync(Input());

        Assert.True(success);
        Assert.NotNull(entity);
        Assert.Equal(EventStatus.Created, entity!.Status);
        Assert.Equal(QueueMode.Bandoke, entity.Mode);
        Assert.Equal(1, entity.VenueId);
        _events.Verify(e => e.AddAsync(It.IsAny<Event>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_EmptyName_Fails_NameIsRequired()
    {
        // [AC] REQ-QUEUE-02: name is required
        var (success, message, _) = await _sut.CreateAsync(Input(name: "  "));

        Assert.False(success);
        Assert.Equal("Name is required", message);
        VerifyNothingChanged();
    }

    [Fact]
    public async Task CreateAsync_NameOf101Chars_Fails_Max100()
    {
        // [AC] REQ-QUEUE-02: name at most 100 characters
        var (success, message, _) = await _sut.CreateAsync(Input(name: new string('a', 101)));

        Assert.False(success);
        Assert.Equal("Name must be 100 characters or fewer", message);
        VerifyNothingChanged();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CreateAsync_NoVenueSelected_Fails_SelectAVenue_WithoutVenueLookup(int venueId)
    {
        // [AC] REQ-QUEUE-02: venue is required ("Select a venue"); BUG-107 no repository lookup with id <= 0
        var (success, message, _) = await _sut.CreateAsync(Input(venueId: venueId));

        Assert.False(success);
        Assert.Equal("Select a venue", message);
        _venues.Verify(v => v.GetByIdAsync(It.Is<int>(i => i <= 0)), Times.Never);
        VerifyNothingChanged();
    }

    [Fact]
    public async Task UpdateAsync_NoVenueSelected_Fails_SelectAVenue_WithoutVenueLookup()
    {
        // [AC] REQ-QUEUE-02a: update validates venue like create; BUG-107 no repository lookup with id 0
        GivenEvent(EventStatus.Created);

        var (success, message, _) = await _sut.UpdateAsync(5, Input(venueId: 0));

        Assert.False(success);
        Assert.Equal("Select a venue", message);
        _venues.Verify(v => v.GetByIdAsync(It.Is<int>(i => i <= 0)), Times.Never);
        VerifyNothingChanged();
    }

    [Fact]
    public async Task CreateAsync_UnknownVenue_Fails_SelectAVenue()
    {
        // [AC] REQ-QUEUE-02: venue must exist
        var (success, message, _) = await _sut.CreateAsync(Input(venueId: 99));

        Assert.False(success);
        Assert.Equal("Select a venue", message);
        VerifyNothingChanged();
    }

    [Fact]
    public async Task CreateAsync_EndBefore15Minutes_Fails()
    {
        // [AC] REQ-QUEUE-02: end at least 15 minutes after start
        var (success, message, _) = await _sut.CreateAsync(Input(end: Start.AddMinutes(14)));

        Assert.False(success);
        Assert.Equal("End must be 15 minutes to 24 hours after start", message);
        VerifyNothingChanged();
    }

    [Fact]
    public async Task CreateAsync_EndAfter24Hours_Fails()
    {
        // [AC] REQ-QUEUE-02: end at most 24 hours after start
        var (success, message, _) = await _sut.CreateAsync(Input(end: Start.AddHours(24).AddMinutes(1)));

        Assert.False(success);
        Assert.Equal("End must be 15 minutes to 24 hours after start", message);
        VerifyNothingChanged();
    }

    [Fact]
    public async Task CreateAsync_DuplicateNameSameVenueDate_Fails()
    {
        // [AC] REQ-QUEUE-02: name unique per venue per scheduled date
        _events.Setup(e => e.NameExistsAtVenueOnDateAsync("Friday Night", 1, Start, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var (success, message, _) = await _sut.CreateAsync(Input());

        Assert.False(success);
        Assert.Equal("An event with this name already exists at this venue on this date", message);
        VerifyNothingChanged();
    }

    [Fact]
    public async Task UpdateAsync_Created_UpdatesFields()
    {
        // [AC] REQ-QUEUE-02a: a Created event can be edited
        GivenEvent(EventStatus.Created);

        var (success, _, entity) = await _sut.UpdateAsync(5, Input(name: "New name", mode: QueueMode.MechanicalKaraoke));

        Assert.True(success);
        Assert.Equal("New name", entity!.Name);
        Assert.Equal(QueueMode.MechanicalKaraoke, entity.Mode);
        Assert.Equal(Start, entity.ScheduledStartTime);
        _events.Verify(e => e.UpdateAsync(It.Is<Event>(x => x.Name == "New name"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(EventStatus.Started)]
    [InlineData(EventStatus.Paused)]
    [InlineData(EventStatus.Finished)]
    public async Task UpdateAsync_StartedPausedFinished_Fails_OnlyCreatedCanBeEdited(EventStatus status)
    {
        // [AC] REQ-QUEUE-02a: only a Created event can be edited
        GivenEvent(status);

        var (success, message, _) = await _sut.UpdateAsync(5, Input());

        Assert.False(success);
        Assert.Equal("Only a Created event can be edited", message);
        VerifyNothingChanged();
    }

    [Fact]
    public async Task DeleteAsync_CreatedNoEntries_Deletes()
    {
        // [AC] REQ-QUEUE-04: a Created event with zero entries is deletable
        GivenEvent(EventStatus.Created);
        _entries.Setup(r => r.AnyForEventAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var (success, _) = await _sut.DeleteAsync(5);

        Assert.True(success);
        _events.Verify(e => e.DeleteAsync(5, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(EventStatus.Started)]
    [InlineData(EventStatus.Paused)]
    public async Task DeleteAsync_StartedOrPaused_Fails_EndTheEventFirst(EventStatus status)
    {
        // [AC] REQ-QUEUE-04a: Started or Paused event cannot be deleted
        GivenEvent(status);

        var (success, message) = await _sut.DeleteAsync(5);

        Assert.False(success);
        Assert.Equal("End the event before deleting it", message);
        VerifyNothingChanged();
    }

    [Fact]
    public async Task DeleteAsync_Finished_Fails()
    {
        // [AC] REQ-QUEUE-04b: a Finished event keeps its history
        GivenEvent(EventStatus.Finished);

        var (success, message) = await _sut.DeleteAsync(5);

        Assert.False(success);
        Assert.Equal("A finished event keeps its history and cannot be deleted", message);
        VerifyNothingChanged();
    }

    [Fact]
    public async Task DeleteAsync_CreatedWithEntries_Fails()
    {
        // [AC] REQ-QUEUE-04c: entries in any status (including Removed) block the delete
        GivenEvent(EventStatus.Created);
        _entries.Setup(r => r.AnyForEventAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var (success, message) = await _sut.DeleteAsync(5);

        Assert.False(success);
        Assert.Equal("This event has queue activity and cannot be deleted", message);
        VerifyNothingChanged();
    }

    [Fact]
    public async Task GetPagedForListAsync_DelegatesToRepository_ReturnsItemsAndTotal()
    {
        // [AC] REQ-QUEUE-01: the list comes from the repository
        IReadOnlyList<EventListItemDto> items =
            [new(1, "A", "Bar", Start, EventStatus.Created, QueueMode.Bandoke, 0)];
        _events.Setup(e => e.GetPagedForListAsync(2, 20, "fri", It.IsAny<CancellationToken>()))
            .ReturnsAsync((items, 41));

        var (result, total) = await _sut.GetPagedForListAsync(2, 20, "fri");

        Assert.Same(items, result);
        Assert.Equal(41, total);
    }
}
