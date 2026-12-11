using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.UI.Services;

namespace MyVocaList.Tests.Unit.ViewModels;

/// <summary>Unsaved-changes guard of the person form (change 2026-12-02).</summary>
public class PersonFormViewModelUnsavedChangesTests
{
    private readonly Mock<IPersonService> _service = new();
    private readonly Mock<INavigationService> _navigation = new();

    private PersonFormViewModel CreateSut() =>
        new(_service.Object, new Mock<ISnackbarComponent>().Object, _navigation.Object,
            new Mock<ILogger<PersonFormViewModel>>().Object);

    // The query setters in the order Shell applies them.
    private static void ApplyQuery(PersonFormViewModel sut, string id, string name, string day, string month, string email)
    {
        sut.PersonIdRaw = id;
        sut.PersonName = name;
        sut.PersonBirthDayRaw = day;
        sut.PersonBirthMonthRaw = month;
        sut.PersonEmail = email;
    }

    private PersonFormViewModel OpenNew()
    {
        var sut = CreateSut();
        sut.CompleteHydration();
        return sut;
    }

    private PersonFormViewModel OpenEdit()
    {
        var sut = CreateSut();
        ApplyQuery(sut, "7", "John Doe", "15", "3", "john@example.com");
        sut.CompleteHydration();
        return sut;
    }

    private static void Change(PersonFormViewModel sut, string field)
    {
        if (field == "name") sut.PersonName = "Jane Doe";
        else if (field == "email") sut.PersonEmail = "jane@example.com";
        else if (field == "day") sut.SelectedBirthDay = 16;
        else sut.SelectedBirthMonth = sut.Months[4];
    }

    // [AC] REQ-GUARD-01: a loaded form with nothing changed has no unsaved changes
    [Fact]
    public void LoadedForm_NothingTouched_IsClean()
    {
        Assert.False(OpenEdit().HasUnsavedChanges);
        Assert.False(OpenNew().HasUnsavedChanges);
    }

    // [AC] REQ-GUARD-01: a changed value, birthday included, is an unsaved change
    [Theory]
    [InlineData("name")]
    [InlineData("email")]
    [InlineData("day")]
    [InlineData("month")]
    public void LoadedForm_ValueChanged_IsUnsaved(string field)
    {
        var sut = OpenEdit();

        Change(sut, field);

        Assert.True(sut.HasUnsavedChanges);
    }

    // [AC] REQ-GUARD-01: on a new form any entered value counts
    [Theory]
    [InlineData("name")]
    [InlineData("email")]
    [InlineData("day")]
    [InlineData("month")]
    public void NewForm_ValueEntered_IsUnsaved(string field)
    {
        var sut = OpenNew();

        Change(sut, field);

        Assert.True(sut.HasUnsavedChanges);
    }

    // [AC] REQ-GUARD-02: changing values back leaves the form clean
    [Fact]
    public void LoadedForm_ValuesChangedBack_IsClean()
    {
        var sut = OpenEdit();

        sut.PersonName = "Jane Doe";
        sut.PersonName = "John Doe";
        sut.PersonEmail = string.Empty;
        sut.PersonEmail = "john@example.com";
        sut.SelectedBirthDay = 16;
        sut.SelectedBirthDay = 15;

        Assert.False(sut.HasUnsavedChanges);
    }

    // [AC] REQ-GUARD-03: a singer loaded into the open form (pick or Open) is not a change
    [Theory]
    [InlineData("john@example.com", "15", "3")]
    [InlineData("typed@example.com", "", "")]
    [InlineData("", "2", "2")]
    public void OpenForm_SingerLoadedByQuery_IsClean(string email, string day, string month)
    {
        var sut = OpenNew();
        sut.PersonName = "John Doe";
        sut.PersonEmail = "typed@example.com";

        ApplyQuery(sut, "7", "John Doe", day, month, email);

        Assert.False(sut.HasUnsavedChanges);
        sut.PersonEmail = "later@example.com";
        Assert.True(sut.HasUnsavedChanges);
    }

    // [AC] REQ-GUARD-06: Cancel on a clean form leaves at once
    [Fact]
    public async Task Cancel_CleanForm_LeavesWithoutAsking()
    {
        var sut = OpenEdit();

        await sut.CancelCommand.ExecuteAsync(null);

        Assert.False(sut.IsLeaveSheetVisible);
        _navigation.Verify(n => n.GoToAsync(".."), Times.Once);
    }

    // [AC] REQ-GUARD-04: Cancel on a changed form asks before leaving
    [Fact]
    public async Task Cancel_ChangedForm_AsksAndStaysUntilAnswered()
    {
        var sut = OpenEdit();
        sut.PersonName = "Jane Doe";

        var cancel = sut.CancelCommand.ExecuteAsync(null);

        Assert.True(sut.IsLeaveSheetVisible);
        _navigation.Verify(n => n.GoToAsync(It.IsAny<string>()), Times.Never);

        sut.KeepEditingCommand.Execute(null);
        await cancel;
    }

    // [AC] REQ-GUARD-05: Keep editing stays with the values intact, Discard leaves
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cancel_ChangedForm_FollowsTheAnswer(bool discard)
    {
        var sut = OpenEdit();
        sut.PersonName = "Jane Doe";

        var cancel = sut.CancelCommand.ExecuteAsync(null);
        if (discard) sut.LeaveFormCommand.Execute(null); else sut.KeepEditingCommand.Execute(null);
        await cancel;

        Assert.False(sut.IsLeaveSheetVisible);
        Assert.Equal("Jane Doe", sut.PersonName);
        _navigation.Verify(n => n.GoToAsync(".."), discard ? Times.Once() : Times.Never());
    }

    // [AC] REQ-GUARD-08: the form can be asked from outside through IUnsavedChangesForm
    [Fact]
    public async Task ConfirmLeave_ThroughInterface_ReturnsTheAnswer()
    {
        var sut = OpenEdit();
        IUnsavedChangesForm form = sut;

        var answer = form.ConfirmLeaveAsync();
        sut.LeaveFormCommand.Execute(null);

        Assert.True(await answer);
    }

    // [AC] REQ-GUARD-07: picking a suggested singer replaces the form without asking
    [Fact]
    public async Task SuggestionPick_ChangedForm_NavigatesWithoutAsking()
    {
        var sut = OpenNew();
        sut.PersonName = "Joh";

        await sut.SuggestionSelectedCommand.ExecuteAsync(
            new MyVocaList.Contracts.Models.AutocompleteSuggestion("John Doe", string.Empty, new Person("John Doe") { Id = 7 }));

        Assert.False(sut.IsLeaveSheetVisible);
        _navigation.Verify(n => n.GoToAsync(It.IsAny<string>()), Times.Once);
    }
}
