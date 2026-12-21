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

    [Fact]
    // [AC] REQ-QUEUE-02: a valid save creates the event and closes the form.
    public async Task Save_Valid_CallsCreateAsync_AndCloses()
    {
        _service.Setup(s => s.CreateAsync(It.IsAny<EventInput>(), default))
                .ReturnsAsync((true, "", (Event?)StoredEvent()));
        var sut = CreateSut();
        FillValid(sut);

        await sut.SaveCommand.ExecuteAsync(null);

        _service.Verify(s => s.CreateAsync(
            new EventInput("Friday Night", 3, Start, Start.AddHours(4), QueueMode.MechanicalKaraoke), default), Times.Once);
        _nav.Verify(n => n.GoToAsync(".."), Times.Once);
    }

    [Fact]
    // [AC] REQ-QUEUE-02a: edit mode prefills from the event and saves through UpdateAsync.
    public async Task Save_EditMode_CallsUpdateAsync_PrefilledFromEvent()
    {
        _service.Setup(s => s.GetAsync(7, default)).ReturnsAsync((true, "", (Event?)StoredEvent()));
        _service.Setup(s => s.UpdateAsync(7, It.IsAny<EventInput>(), default))
                .ReturnsAsync((true, "", (Event?)StoredEvent()));
        var sut = CreateSut();
        sut.EventIdRaw = "7";

        await sut.LoadAsync();
        await sut.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Friday Night", sut.EventName);
        _service.Verify(s => s.UpdateAsync(7,
            new EventInput("Friday Night", 3, Start, Start.AddHours(4), QueueMode.Bandoke), default), Times.Once);
        _service.Verify(s => s.CreateAsync(It.IsAny<EventInput>(), default), Times.Never);
        _nav.Verify(n => n.GoToAsync(".."), Times.Once);
    }

    [Fact]
    // [AC] REQ-QUEUE-02: a service validation message is shown verbatim under its field; the form stays open.
    public async Task Save_ServiceReturnsFieldMessage_ShownUnderField()
    {
        _service.Setup(s => s.CreateAsync(It.IsAny<EventInput>(), default))
                .ReturnsAsync((false, "Name is required", (Event?)null));
        var sut = CreateSut();
        FillValid(sut);

        await sut.SaveCommand.ExecuteAsync(null);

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
    // [AC] REQ-QUEUE-02a: the service refuses an edit of a non-Created event; its message is shown and the form stays open.
    public async Task OpenForNonCreatedEvent_IsRefusedByService_MessageShown()
    {
        _service.Setup(s => s.GetAsync(7, default)).ReturnsAsync((true, "", (Event?)StoredEvent()));
        _service.Setup(s => s.UpdateAsync(7, It.IsAny<EventInput>(), default))
                .ReturnsAsync((false, "Only a Created event can be edited", (Event?)null));
        var sut = CreateSut();
        sut.EventIdRaw = "7";
        await sut.LoadAsync();

        await sut.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Only a Created event can be edited", sut.FeedbackText);
        _nav.Verify(n => n.GoToAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-QUEUE-02: picking a venue sets the id and the name and clears the venue error.
    public void SelectVenue_SetsIdAndName_ClearsError()
    {
        var sut = CreateSut();
        sut.VenueErrorText = "Select a venue";

        sut.SelectVenueCommand.Execute(new AutocompleteSuggestion("Blue Bar", "", new VenueListItemDto { Id = 9, Name = "Blue Bar" }));

        Assert.Equal(9, sut.VenueId);
        Assert.Equal("Blue Bar", sut.VenueName);
        Assert.Equal(string.Empty, sut.VenueErrorText);
    }

    [Fact]
    // [AC] REQ-QUEUE-02: clearing the venue resets the id and the name.
    public void ClearVenue_ResetsIdAndName()
    {
        var sut = CreateSut();
        sut.VenueId = 3;
        sut.VenueName = "Blue Bar";

        sut.ClearVenueCommand.Execute(null);

        Assert.Null(sut.VenueId);
        Assert.Equal(string.Empty, sut.VenueName);
    }

    [Fact]
    // [AC] REQ-QUEUE-02a: edit mode shows the stored venue's name.
    public async Task Load_EditMode_PrefillsVenueName()
    {
        _service.Setup(s => s.GetAsync(7, default)).ReturnsAsync((true, "", (Event?)StoredEvent()));
        _venues.Setup(v => v.GetVenueForEditAsync(3, default))
               .ReturnsAsync(new VenueEditDto(3, "Blue Bar", null, new VenueAddress(null, null, null, null, null, null), null, null));
        var sut = CreateSut();
        sut.EventIdRaw = "7";

        await sut.LoadAsync();

        Assert.Equal("Blue Bar", sut.VenueName);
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
    // [AC] REQ-QUEUE-02: save sends the picked venue id.
    public async Task Save_AfterPickingVenue_SendsPickedVenueId()
    {
        _service.Setup(s => s.CreateAsync(It.IsAny<EventInput>(), default))
                .ReturnsAsync((true, "", (Event?)StoredEvent()));
        var sut = CreateSut();
        FillValid(sut);
        sut.SelectVenueCommand.Execute(new AutocompleteSuggestion("Blue Bar", "", new VenueListItemDto { Id = 9, Name = "Blue Bar" }));

        await sut.SaveCommand.ExecuteAsync(null);

        _service.Verify(s => s.CreateAsync(It.Is<EventInput>(i => i.VenueId == 9), default), Times.Once);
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

    [Fact]
    // [AC] REQ-QUEUE-02a: the form is titled Edit Event once the id arrives, New Event otherwise.
    public void PageTitle_FollowsEventId()
    {
        var sut = CreateSut();
        Assert.Equal("New Event", sut.PageTitle);
        sut.EventIdRaw = "7";
        Assert.Equal("Edit Event", sut.PageTitle);
    }

    [Fact]
    // [AC] REQ-QUEUE-02: the schedule error clears when a picker value changes.
    public void ScheduleError_ClearsWhenEndChanges()
    {
        var sut = CreateSut();
        sut.ScheduleErrorText = "End must be 15 minutes to 24 hours after start";
        sut.ScheduledEnd = sut.ScheduledStart.AddHours(3);
        Assert.Equal(string.Empty, sut.ScheduleErrorText);
    }
}
