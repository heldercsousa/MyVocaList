using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.UI.Services;

namespace MyVocaList.Tests.Unit.ViewModels;

/// <summary>Level B tests for the event form (queue-management T-042a).</summary>
public class EventFormViewModelTests
{
    private readonly Mock<IEventService> _service = new();
    private readonly Mock<INavigationService> _nav = new();

    private EventFormViewModel CreateSut() =>
        new(_service.Object, _nav.Object, new Mock<ILogger<EventFormViewModel>>().Object);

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
}
