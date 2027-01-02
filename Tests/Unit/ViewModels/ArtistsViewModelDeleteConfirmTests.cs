using MyVocaList.Domain.ReadModels;
using MyVocaList.UI.Services;

namespace MyVocaList.Tests.Unit.ViewModels;

public class ArtistsViewModelDeleteConfirmTests
{
    private readonly Mock<IArtistService> _artistServiceMock = new();
    private readonly Mock<ISnackbarComponent> _snackMock = new();
    private readonly Mock<INavigationService> _navigationMock = new();
    private readonly Mock<ILogger<ArtistsViewModel>> _loggerMock = new();

    private ArtistsViewModel CreateSut() =>
        new(_artistServiceMock.Object, _snackMock.Object, _navigationMock.Object, _loggerMock.Object);

    [Theory]
    // [AC] REQ-CATPROP-10: the confirmation names one artist, or counts several, and says their catalog entries will also be removed.
    [InlineData(false, "Delete 'Ramones'? Their catalog entries will also be removed.")]
    [InlineData(true, "Delete 2 artists? Their catalog entries will also be removed.")]
    public void ConfirmText_MentionsCatalogEntries(bool several, string expected)
    {
        var sut = CreateSut();
        sut.ItemLongPressCommand.Execute(new ArtistListItem(1, "Ramones", "Local", 0));
        if (several)
            sut.ToggleItemSelectionCommand.Execute(new ArtistListItem(2, "Blondie", "Local", 0));

        sut.DeleteSelectedCommand.Execute(null);

        Assert.Equal(expected, sut.ConfirmMessage);
    }
}
