using MyVocaList.Contracts.DTOs.List;
using MyVocaList.Contracts.DTOs.Venues;
using MyVocaList.Contracts.Enums;
using MyVocaList.Contracts.Models;
using MyVocaList.Domain.Entities;
using MyVocaList.UI.Services;

namespace MyVocaList.Tests.Unit.ViewModels;

/// <summary>Level B tests for the event form (queue-management T-042a).</summary>
public class EventFormViewModelTests
{
    private readonly Mock<IEventService> _service = new();
    private readonly Mock<INavigationService> _nav = new();
    private readonly Mock<IVenueService> _venues = new();

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 20, 18, 10, 0, TimeSpan.Zero));

    private sealed class FakeTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private EventFormViewModel CreateSut() =>
        new(_service.Object, _venues.Object, _nav.Object, new Mock<ILogger<EventFormViewModel>>().Object, _time);

    private static readonly DateTime Start = new(2026, 12, 20, 20, 0, 0);

    private static Event StoredEvent() => new()
    {
        Id = 7, Name = "Friday Night", VenueId = 3, Venue = null!,
        ScheduledStartTime = Start, ScheduledEndTime = Start.AddHours(4), Mode = QueueMode.Bandoke,
    };

    private void FillValid(EventFormViewModel sut)
    {
        sut.EventName = "Friday Night";
        sut.VenueId = 3;
        sut.ScheduledStart = Start;
        sut.ScheduledEnd = Start.AddHours(4);
        sut.Mode = QueueMode.MechanicalKaraoke;
    }

    [Theory]
    // [AC] REQ-QUEUE-02: a valid save creates the event with the venue in the form (the picked one when a venue was picked) and closes the form; picking a venue sets its id and name and clears the venue error.
    [InlineData(false, 3)]
    [InlineData(true, 9)]
    public async Task Save_New_SendsVenueAndCloses(bool picked, int expectedVenueId)
    {
        _service.Setup(s => s.CreateAsync(It.IsAny<EventInput>(), default))
                .ReturnsAsync((true, "", (Event?)StoredEvent()));
        var sut = CreateSut();
        FillValid(sut);
        if (picked)
        {
            sut.VenueErrorText = "Select a venue";
            sut.SelectVenueCommand.Execute(new AutocompleteSuggestion("Blue Bar", "", new VenueListItemDto { Id = 9, Name = "Blue Bar" }));

            Assert.Equal(9, sut.VenueId);
            Assert.Equal("Blue Bar", sut.VenueName);
            Assert.Equal(string.Empty, sut.VenueErrorText);
        }

        await sut.SaveCommand.ExecuteAsync(null);

        _service.Verify(s => s.CreateAsync(
            new EventInput("Friday Night", expectedVenueId, Start, Start.AddHours(4), QueueMode.MechanicalKaraoke), default), Times.Once);
        _nav.Verify(n => n.GoToAsync(".."), Times.Once);
    }

    [Fact]
    // [AC] REQ-QUEUE-02a: edit mode prefills the event and its venue name from the stored event and saves through UpdateAsync.
    public async Task EditMode_PrefillsAndUpdates()
    {
        _service.Setup(s => s.GetAsync(7, default)).ReturnsAsync((true, "", (Event?)StoredEvent()));
        _service.Setup(s => s.UpdateAsync(7, It.IsAny<EventInput>(), default))
                .ReturnsAsync((true, "", (Event?)StoredEvent()));
        _venues.Setup(v => v.GetVenueForEditAsync(3, default))
               .ReturnsAsync(new VenueEditDto(3, "Blue Bar", null, new VenueAddress(null, null, null, null, null, null), null, null));
        var sut = CreateSut();
        sut.EventIdRaw = "7";

        await sut.LoadAsync();
        await sut.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Friday Night", sut.EventName);
        Assert.Equal("Blue Bar", sut.VenueName);
        _service.Verify(s => s.UpdateAsync(7,
            new EventInput("Friday Night", 3, Start, Start.AddHours(4), QueueMode.Bandoke), default), Times.Once);
        _service.Verify(s => s.CreateAsync(It.IsAny<EventInput>(), default), Times.Never);
        _nav.Verify(n => n.GoToAsync(".."), Times.Once);
    }

    [Theory]
    // [AC] REQ-QUEUE-02: a service refusal or validation message is shown verbatim (under its field on add, in the feedback line on edit); the form stays open.
    [InlineData(false)]
    [InlineData(true)]
    public async Task Save_Refused_MessageShownInPlace(bool editMode)
    {
        var sut = CreateSut();
        if (editMode)
        {
            _service.Setup(s => s.GetAsync(7, default)).ReturnsAsync((true, "", (Event?)StoredEvent()));
            _service.Setup(s => s.UpdateAsync(7, It.IsAny<EventInput>(), default))
                    .ReturnsAsync((false, "Only a Created event can be edited", (Event?)null));
            sut.EventIdRaw = "7";
            await sut.LoadAsync();
        }
        else
        {
            _service.Setup(s => s.CreateAsync(It.IsAny<EventInput>(), default))
                    .ReturnsAsync((false, "Name is required", (Event?)null));
            FillValid(sut);
        }

        await sut.SaveCommand.ExecuteAsync(null);

        if (editMode)
            Assert.Equal("Only a Created event can be edited", sut.FeedbackText);
        else
            Assert.Equal("Name is required", sut.NameErrorText);
        _nav.Verify(n => n.GoToAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-QUEUE-50: mode offers exactly two options and is required.
    public async Task Mode_IsRequiredTwoOptions()
    {
        var sut = CreateSut();
        FillValid(sut);
        sut.Mode = null;

        await sut.SaveCommand.ExecuteAsync(null);

        Assert.Equal([QueueMode.MechanicalKaraoke, QueueMode.Bandoke], sut.ModeOptions);
        Assert.Equal("Select a mode", sut.ModeErrorText);
        _service.Verify(s => s.CreateAsync(It.IsAny<EventInput>(), default), Times.Never);
    }

    [Fact]
    // [AC] REQ-QUEUE-02: the venue option source returns the venues matching the typed text.
    public async Task VenueOptionSource_ReturnsMatches()
    {
        _venues.Setup(v => v.GetPagedVenuesForListAsync(1, It.IsAny<int>(), "blu"))
               .ReturnsAsync((new[] { new VenueListItemDto { Id = 9, Name = "Blue Bar", AddressSummary = "Main St, Lisbon" } }.AsEnumerable(), 1));
        var sut = CreateSut();

        var options = await sut.VenueOptionSource.SearchAsync("blu", default);

        var option = Assert.Single(options);
        Assert.Equal("Blue Bar", option.Headline);
        Assert.Equal("Main St, Lisbon", option.SupportingText);
    }

    [Fact]
    // [AC] REQ-QUEUE-02: editing the venue text after a pick invalidates the selection, so the save sends no stale venue.
    public async Task Save_AfterPickingVenueThenEditingText_SendsNoVenueId()
    {
        _service.Setup(s => s.CreateAsync(It.IsAny<EventInput>(), default))
                .ReturnsAsync((false, "Select a venue", (Event?)null));
        var sut = CreateSut();
        FillValid(sut);
        sut.SelectVenueCommand.Execute(new AutocompleteSuggestion("Blue Bar", "", new VenueListItemDto { Id = 9, Name = "Blue Bar" }));

        sut.VenueName = "Blue Ba";
        await sut.SaveCommand.ExecuteAsync(null);

        Assert.Null(sut.VenueId);
        _service.Verify(s => s.CreateAsync(It.Is<EventInput>(i => i.VenueId == 0), default), Times.Once);
        Assert.Equal("Select a venue", sut.VenueErrorText);
    }

    [Fact]
    // [AC] REQ-QUEUE-02: a new event defaults to the next half hour, two hours long.
    public void New_DefaultsStartToNextHalfHour_AndEndTwoHoursLater()
    {
        var sut = CreateSut();
        Assert.Equal(new DateTime(2026, 12, 20, 18, 30, 0), sut.ScheduledStart);
        Assert.Equal(new DateTime(2026, 12, 20, 20, 30, 0), sut.ScheduledEnd);
    }
}
