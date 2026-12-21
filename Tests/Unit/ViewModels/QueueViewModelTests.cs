using MyVocaList.Navigation;
using MyVocaList.Contracts.Enums;
using MyVocaList.UI.Services;

namespace MyVocaList.Tests.Unit.ViewModels;

public class QueueViewModelTests
{
    private readonly Mock<IEventService> _eventService = new();
    private readonly Mock<INavigationService> _navigation = new();
    private readonly Mock<ILogger<QueueViewModel>> _logger = new();

    private QueueViewModel CreateSut() => new(_eventService.Object, _navigation.Object, _logger.Object);

    private static EventListItemDto Row(int id = 1, EventStatus status = EventStatus.Created, int entries = 0) =>
        new(id, "Open Mic Night", "Bar", new DateTime(2026, 12, 20, 20, 0, 0), status, QueueMode.MechanicalKaraoke, entries);

    private void SetupList(params EventListItemDto[] rows) =>
        _eventService.Setup(s => s.GetPagedForListAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((rows.ToList() as IReadOnlyList<EventListItemDto>, rows.Length));

    [Theory]
    [InlineData(EventStatus.Created, true)]
    [InlineData(EventStatus.Started, false)]
    [InlineData(EventStatus.Paused, false)]
    [InlineData(EventStatus.Finished, false)]
    // [AC] REQ-QUEUE-02a: Edit is offered only while the event is Created.
    public void IsEditVisible_OnlyForCreated(EventStatus status, bool expected) =>
        Assert.Equal(expected, QueueViewModel.IsEditVisible(Row(status: status)));

    [Theory]
    [InlineData(EventStatus.Created, 0, true)]
    [InlineData(EventStatus.Created, 3, false)]
    [InlineData(EventStatus.Started, 0, false)]
    [InlineData(EventStatus.Finished, 0, false)]
    // [AC] REQ-QUEUE-04d: Delete is offered only for a Created event with no entries.
    public void IsDeleteVisible_OnlyCreatedWithZeroEntries(EventStatus status, int entries, bool expected) =>
        Assert.Equal(expected, QueueViewModel.IsDeleteVisible(Row(status: status, entries: entries)));

    [Fact]
    // [AC] REQ-QUEUE-04: a confirmed delete calls DeleteAsync and reloads the list.
    public async Task Delete_Confirmed_CallsDeleteAsync_AndReloads()
    {
        var row = Row(7);
        SetupList(row);
        _eventService.Setup(s => s.DeleteAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync((true, "Deleted"));
        var sut = CreateSut();
        await sut.InitializeAsync();

        sut.OpenItemMenuCommand.Execute(row);
        sut.DeleteItemCommand.Execute(null);
        await sut.ConfirmActionCommand.ExecuteAsync(null);

        _eventService.Verify(s => s.DeleteAsync(7, It.IsAny<CancellationToken>()), Times.Once);
        _eventService.Verify(s => s.GetPagedForListAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.AtLeast(2));
    }

    [Fact]
    // [AC] REQ-QUEUE-04d: a refused delete shows the service message in the feedback line.
    public async Task Delete_ServiceRefuses_ShowsServiceMessageInFeedbackLine()
    {
        var row = Row(7);
        SetupList(row);
        _eventService.Setup(s => s.DeleteAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync((false, "Event has entries."));
        var sut = CreateSut();
        await sut.InitializeAsync();

        sut.OpenItemMenuCommand.Execute(row);
        sut.DeleteItemCommand.Execute(null);
        await sut.ConfirmActionCommand.ExecuteAsync(null);

        Assert.Equal("Event has entries.", sut.FeedbackMessage);
    }

    [Fact]
    // [AC] REQ-QUEUE-03: tapping a row opens the live screen with the event id.
    public async Task TapRow_NavigatesToLiveScreenWithEventId()
    {
        var row = Row(5);
        SetupList(row);
        var sut = CreateSut();
        await sut.InitializeAsync();

        await sut.ItemTapCommand.ExecuteAsync(row);

        _navigation.Verify(n => n.GoToAsync($"{Routes.QueueLive}?eventId=5"), Times.Once);
    }

    [Fact]
    // [AC] REQ-QUEUE-01: the list loads through the CRUD list base, off the UI thread, with the shimmer flag.
    public async Task Load_UsesCrudListBaseOffUiThread_ShimmerFlag()
    {
        var original = SynchronizationContext.Current;
        var uiContext = new SingleThreadContext();
        SynchronizationContext? contextDuringFetch = null;
        _eventService.Setup(s => s.GetPagedForListAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Callback(() => contextDuringFetch = SynchronizationContext.Current)
            .ReturnsAsync((new List<EventListItemDto> { Row() } as IReadOnlyList<EventListItemDto>, 1));
        var sut = CreateSut();
        Assert.True(sut.IsInitialLoading);

        try
        {
            SynchronizationContext.SetSynchronizationContext(uiContext);
            var init = sut.InitializeAsync();
            SynchronizationContext.SetSynchronizationContext(original);
            await init.WaitAsync(TimeSpan.FromSeconds(5));
        }
        finally { SynchronizationContext.SetSynchronizationContext(original); }

        Assert.False(sut.IsInitialLoading);
        Assert.Single(sut.Events);
        Assert.NotSame(uiContext, contextDuringFetch);
    }

    private sealed class SingleThreadContext : SynchronizationContext { }

    [Theory]
    [InlineData(EventStatus.Created, 0, true, true)]
    [InlineData(EventStatus.Created, 2, true, false)]
    [InlineData(EventStatus.Started, 0, false, false)]
    // [AC] REQ-QUEUE-04d: the row menu offers Delete only for a deletable event (Edit only while Created).
    public void RowMenuCommands_CanExecute_FollowRowRules(EventStatus status, int entries, bool edit, bool delete)
    {
        var sut = CreateSut();
        sut.OpenItemMenuCommand.Execute(Row(status: status, entries: entries));

        Assert.Equal(edit, sut.EditItemCommand.CanExecute(null));
        Assert.Equal(delete, sut.DeleteItemCommand.CanExecute(null));
    }

    [Fact]
    // [AC] REQ-QUEUE-02a: the row menu Edit opens the event form, not the live screen.
    public async Task RowMenuEdit_OpensEventForm()
    {
        var sut = CreateSut();
        sut.OpenItemMenuCommand.Execute(Row(id: 7));

        await sut.EditItemCommand.ExecuteAsync(null);

        _navigation.Verify(n => n.GoToAsync($"{Routes.EventForm}?eventId=7"), Times.Once);
    }
}
