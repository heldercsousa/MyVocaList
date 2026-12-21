using MyVocaList.Contracts.Models;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.Entity;
using MyVocaList.UI.Models;

namespace MyVocaList.Tests.Unit.ViewModels;

/// <summary>Level B tests for the Add-singer sheet (queue-management T-048).</summary>
public class AddSingerSheetViewModelTests
{
    private const int EventId = 7;

    private readonly Mock<IPersonService> _persons = new();
    private readonly Mock<IQueueService> _queue = new();

    private AddSingerSheetViewModel CreateSut()
    {
        var sut = new AddSingerSheetViewModel(_persons.Object, _queue.Object);
        sut.Open(EventId);
        return sut;
    }

    private static Person Ana() => new("Ana Souza") { Id = 3 };

    [Fact]
    // [AC] REQ-QUEUE-25: typing a name searches existing persons, at most 20 matches.
    public async Task Typing_CallsSearchPersonsAsyncWithMax20()
    {
        _persons.Setup(p => p.SearchPersonsAsync("Ana", 20, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { Ana() });
        var sut = CreateSut();

        var options = await sut.OptionSource.SearchAsync("Ana", default);

        _persons.Verify(p => p.SearchPersonsAsync("Ana", 20, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Single(options);
        Assert.Equal(3, ((Person)options[0].Data).Id);
    }

    [Fact]
    // [AC] REQ-QUEUE-26: picking a match appends that person and closes the sheet.
    public async Task PickMatch_CallsAddSingerAsync_ClosesSheet()
    {
        _queue.Setup(q => q.AddSingerAsync(EventId, 3, It.IsAny<CancellationToken>()))
              .ReturnsAsync((true, "", (QueueEntry?)null));
        var sut = CreateSut();
        var added = 0;
        sut.SingerAdded += (_, _) => added++;

        await sut.SelectCommand.ExecuteAsync(new AutocompleteSuggestion("Ana Souza", "", Ana()));

        _queue.Verify(q => q.AddSingerAsync(EventId, 3, It.IsAny<CancellationToken>()), Times.Once);
        Assert.False(sut.IsOpen);
        Assert.Equal(1, added);
    }

    [Fact]
    // [AC] REQ-QUEUE-27: no match offers "Add <typed name>", which creates the person and the entry in one step.
    public async Task NoMatch_OffersAddTypedName_CallsAddNewSingerAsync()
    {
        _persons.Setup(p => p.SearchPersonsAsync("Zed", 20, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<Person>());
        _queue.Setup(q => q.AddNewSingerAsync(EventId, "Zed", It.IsAny<CancellationToken>()))
              .ReturnsAsync((true, "", (QueueEntry?)null));
        var sut = CreateSut();
        sut.TypedName = "Zed";

        await sut.OptionSource.SearchAsync("Zed", default);

        Assert.True(sut.OffersAddTypedName);
        Assert.Equal("Add Zed", sut.AddTypedNameText);

        await sut.AddTypedNameCommand.ExecuteAsync(null);

        _queue.Verify(q => q.AddNewSingerAsync(EventId, "Zed", It.IsAny<CancellationToken>()), Times.Once);
        Assert.False(sut.IsOpen);
    }

    [Fact]
    // [AC] REQ-QUEUE-27: a creation failure keeps the sheet open and shows the validation message.
    public async Task CreationFails_SheetStaysOpen_ShowsMessage()
    {
        _queue.Setup(q => q.AddNewSingerAsync(EventId, "Z", It.IsAny<CancellationToken>()))
              .ReturnsAsync((false, "Name is too short", (QueueEntry?)null));
        var sut = CreateSut();
        sut.TypedName = "Z";

        await sut.AddTypedNameCommand.ExecuteAsync(null);

        Assert.True(sut.IsOpen);
        Assert.Equal("Name is too short", sut.Message);
    }

    [Fact]
    // [AC] REQ-QUEUE-27a: an already queued person closes the sheet and reports the message to the host's feedback line.
    public async Task AlreadyInQueue_ClosesSheet_RaisesAlreadyInQueue()
    {
        _queue.Setup(q => q.AddSingerAsync(EventId, 3, It.IsAny<CancellationToken>()))
              .ReturnsAsync((false, "Already in the queue", (QueueEntry?)null));
        var sut = CreateSut();
        sut.Open(EventId);
        string? raised = null;
        sut.AlreadyInQueue += (_, m) => raised = m;

        await sut.SelectCommand.ExecuteAsync(new AutocompleteSuggestion("Ana Souza", "", Ana()));

        Assert.Equal("Already in the queue", raised);
        Assert.False(sut.IsOpen);
        _queue.Verify(q => q.AddNewSingerAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
