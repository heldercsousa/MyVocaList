namespace MyVocaList.Tests.Unit.ViewModels;

public class PersonsViewModelTests
{
    private readonly Mock<IPersonService> _serviceMock = new();
    private readonly Mock<ISnackbarComponent> _snackMock = new();
    private readonly Mock<ILogger<PersonsViewModel>> _loggerMock = new();

    private PersonsViewModel CreateSut() =>
        new(_serviceMock.Object, _snackMock.Object, _loggerMock.Object);

    [Fact]
    public async Task InitializeAsync_EmptyDb_SetsIsEmptyNoPersons()
    {
        _serviceMock.Setup(s => s.GetPagedPersonsForListAsync(1, 20, null, default))
                    .ReturnsAsync((Enumerable.Empty<PersonListItemDto>(), 0));

        var sut = CreateSut();
        await sut.InitializeAsync();

        Assert.True(sut.IsEmptyNoPersons);
        Assert.False(sut.IsEmptyNoResults);
        Assert.False(sut.IsInitialLoading);
    }
}
