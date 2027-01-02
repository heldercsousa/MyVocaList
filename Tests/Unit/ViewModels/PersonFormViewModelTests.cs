using MyVocaList.Domain.Constants;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.ReadModels;
using MyVocaList.UI.Models;
using MyVocaList.UI.Services;

namespace MyVocaList.Tests.Unit.ViewModels;

public class PersonFormViewModelTests
{
    private readonly Mock<IPersonService> _serviceMock = new();
    private readonly Mock<ISnackbarComponent> _snackMock = new();
    private readonly Mock<INavigationService> _navigationMock = new();
    private readonly Mock<ILogger<PersonFormViewModel>> _loggerMock = new();

    // BUG-088: the same-name query is empty by default, so each save test only sets up the path it covers
    // (the sheet rules themselves are tested in PersonFormViewModelBug088Tests).
    public PersonFormViewModelTests()
    {
        _serviceMock.Setup(s => s.GetSameNamePersonsAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SameNameResult([], 0));
    }

    private PersonFormViewModel CreateSut() =>
        new(_serviceMock.Object, _snackMock.Object, _navigationMock.Object, _loggerMock.Object);

    // ── Derived properties ────────────────────────────────────────────────

    // ── SaveCommand: validation errors set HasError properties ───────────

    // ── SearchPersonsCommand ──────────────────────────────────────────────

    // ── Character counter ─────────────────────────────────────────────────

    // ── Name field: blur-first validation (Form Validation Standard) ──────

    [Fact]
    // [AC] R3: While NOT in error, keystrokes do not run validation (no "impatient teacher").
    public void OnPersonNameChanged_NotInError_DoesNotValidate()
    {
        var sut = CreateSut();
        sut.CompleteHydration();

        sut.PersonName = "A";   // invalid, but field is not yet in error

        Assert.False(sut.NameHasError);
        _serviceMock.Verify(s => s.ValidateNameInput(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    // [AC] R2: While in error, a keystroke that makes the field valid clears the error immediately.
    public void OnPersonNameChanged_WhileInError_ClearsErrorWhenValid()
    {
        var sut = CreateSut();
        sut.CompleteHydration();
        sut.PersonName = "A";
        _serviceMock.Setup(s => s.ValidateNameInput("A")).Returns((false, "Name too short. Minimum 2 characters."));
        sut.ValidateNameCommand.Execute(null);
        Assert.True(sut.NameHasError);

        _serviceMock.Setup(s => s.ValidateNameInput("John Doe")).Returns((true, ""));
        sut.PersonName = "John Doe";

        Assert.False(sut.NameHasError);
        Assert.Empty(sut.NameErrorText);
    }

    [Fact]
    // [AC] Edit-mode dirty-guard: hydration (query-property pre-population) must not mark the name field
    // dirty, so a pre-filled invalid value does not flash an error before the user interacts.
    public void OnPersonNameChanged_DuringHydration_DoesNotDirtyOrValidateOnBlur()
    {
        var sut = CreateSut();   // _isHydrating still true — CompleteHydration() not called

        sut.PersonName = "A";                 // simulates Shell QueryProperty pre-population
        sut.ValidateNameCommand.Execute(null); // simulates a blur that happens before OnAppearing runs

        Assert.False(sut.NameHasError);
        Assert.Empty(sut.NameErrorText);
        _serviceMock.Verify(s => s.ValidateNameInput(It.IsAny<string>()), Times.Never);
    }

    // ── Birthday dropdowns: Day list, month clamp, validation, hydration ─────

    // [AC] REQ-BDAY-02: The Birth day list holds only the days valid for the selected month; with no month it holds 1 to 31.
    [Theory]
    [InlineData(null, 31)]
    [InlineData(1, 31)]
    [InlineData(2, 29)]
    [InlineData(4, 30)]
    [InlineData(9, 30)]
    [InlineData(12, 31)]
    public void Days_FollowMonth(int? month, int expectedDays)
    {
        var sut = CreateSut();
        if (month is int number) sut.SelectedBirthMonth = sut.Months.Single(m => m.Number == number);
        else Assert.Null(sut.SelectedBirthMonth);

        Assert.Equal(expectedDays, sut.Days.Count);
        Assert.Equal(1, sut.Days.First());
        Assert.Equal(expectedDays, sut.Days.Last());
    }

    // [AC] REQ-BDAY-06: Save with only a day or only a month shows the error on the empty Birth dropdown and does not save.
    [Theory]
    [InlineData(15, null, true, false)]
    [InlineData(null, 3, false, true)]
    public async Task Save_HalfBirthday_ShowsErrorOnMissingPart(int? day, int? month, bool errorOnMonth, bool errorOnDay)
    {
        var sut = CreateSut();
        sut.PersonName = "John Doe";
        sut.SelectedBirthDay = day;
        if (month is int number) sut.SelectedBirthMonth = sut.Months.Single(m => m.Number == number);
        _serviceMock.Setup(s => s.ValidateNameInput("John Doe")).Returns((true, ""));
        _serviceMock.Setup(s => s.ValidateBirthday(day, month)).Returns((false, "Select both day and month"));

        await sut.SaveCommand.ExecuteAsync(null);

        Assert.True(sut.BirthdayHasError);
        Assert.Equal(errorOnMonth, sut.BirthdayErrorOnMonth);
        Assert.Equal(errorOnDay, sut.BirthdayErrorOnDay);
        Assert.Equal("Select both day and month", sut.BirthdayErrorText);
        _serviceMock.Verify(s => s.CreatePersonAsync(It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<string>(), default), Times.Never);
    }

    // [AC] REQ-BDAY-03: Choosing a month clears the day only when that month cannot hold it (31 clears in April, 15 stays).
    [Theory]
    [InlineData(31, null)]
    [InlineData(15, 15)]
    public void MonthChange_KeepsOnlyValidDay(int day, int? expectedDay)
    {
        var sut = CreateSut();
        sut.SelectedBirthMonth = sut.Months.Single(m => m.Number == 3);
        sut.SelectedBirthDay = day;

        sut.SelectedBirthMonth = sut.Months.Single(m => m.Number == 4);

        Assert.Equal(expectedDay, sut.SelectedBirthDay);
        Assert.Equal(30, sut.Days.Count);
    }

    [Fact]
    // [AC] REQ-BDAY-06: While the birthday is in error, a selection that makes it valid clears the error at once.
    public async Task BirthdayDropdown_WhileInError_ClearsErrorWhenValid()
    {
        var sut = CreateSut();
        sut.PersonName = "John Doe";
        sut.SelectedBirthDay = 15;
        _serviceMock.Setup(s => s.ValidateNameInput("John Doe")).Returns((true, ""));
        _serviceMock.Setup(s => s.ValidateBirthday(15, null)).Returns((false, "Select both day and month"));
        await sut.SaveCommand.ExecuteAsync(null);
        Assert.True(sut.BirthdayHasError);

        _serviceMock.Setup(s => s.ValidateBirthday(15, 3)).Returns((true, ""));
        sut.SelectedBirthMonth = sut.Months.Single(m => m.Number == 3);

        Assert.False(sut.BirthdayHasError);
        Assert.Empty(sut.BirthdayErrorText);
    }

    [Fact]
    // [AC] REQ-BDAY-09: Query parameters pre-select the stored day and month in edit mode.
    public void QueryParams_Hydration_PreSelectsDayAndMonth()
    {
        var sut = CreateSut();

        sut.PersonBirthMonthRaw = "2";
        sut.PersonBirthDayRaw = "29";

        Assert.Equal(29, sut.SelectedBirthDay);
        Assert.NotNull(sut.SelectedBirthMonth);
        Assert.Equal("February", sut.SelectedBirthMonth!.Name);
        Assert.Equal(29, sut.Days.Count);
    }

    [Fact]
    // [AC] REQ-BDAY-09: Save sends the selected day and month (as ints) to the service.
    public async Task SaveCommand_CreateMode_PassesDayAndMonthToService()
    {
        var sut = CreateSut();
        sut.PersonName = "John Doe";
        sut.SelectedBirthMonth = sut.Months.Single(m => m.Number == 3);
        sut.SelectedBirthDay = 15;
        _serviceMock.Setup(s => s.ValidateNameInput("John Doe")).Returns((true, ""));
        _serviceMock.Setup(s => s.ValidateBirthday(15, 3)).Returns((true, ""));
        _serviceMock.Setup(s => s.ValidateEmail(null)).Returns((true, ""));
        _serviceMock.Setup(s => s.CreatePersonAsync("John Doe", 15, 3, null, default))
                    .ReturnsAsync((true, "John Doe registered successfully!", new Person("John Doe")));
        _snackMock.Setup(s => s.ShowSuccessAsync(It.IsAny<string>())).Returns(Task.CompletedTask);

        await sut.SaveCommand.ExecuteAsync(null);

        _serviceMock.Verify(s => s.CreatePersonAsync("John Doe", 15, 3, null, default), Times.Once);
    }

    // ── Email field: blur-first validation ─────────────────────────────────

    [Fact]
    // [AC] R3: While NOT in error, email keystrokes do not run validation.
    public void OnPersonEmailChanged_NotInError_DoesNotValidate()
    {
        var sut = CreateSut();
        sut.CompleteHydration();

        sut.PersonEmail = "notanemail";

        Assert.False(sut.EmailHasError);
        _serviceMock.Verify(s => s.ValidateEmail(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    // [AC] R2: While in error, a keystroke that makes the email valid clears the error immediately.
    public void OnPersonEmailChanged_WhileInError_ClearsErrorWhenValid()
    {
        var sut = CreateSut();
        sut.CompleteHydration();
        sut.PersonEmail = "notanemail";
        _serviceMock.Setup(s => s.ValidateEmail("notanemail")).Returns((false, "Invalid email"));
        sut.ValidateEmailCommand.Execute(null);
        Assert.True(sut.EmailHasError);

        _serviceMock.Setup(s => s.ValidateEmail("singer@example.com")).Returns((true, ""));
        sut.PersonEmail = "singer@example.com";

        Assert.False(sut.EmailHasError);
        Assert.Empty(sut.EmailErrorText);
    }

    [Fact]
    // [AC] Edit-mode dirty-guard: hydration must not mark the email field dirty.
    public void OnPersonEmailChanged_DuringHydration_DoesNotDirtyOrValidateOnBlur()
    {
        var sut = CreateSut();   // hydrating — CompleteHydration() not called

        sut.PersonEmail = "notanemail";            // simulates pre-population with a stale/invalid value
        sut.ValidateEmailCommand.Execute(null);

        Assert.False(sut.EmailHasError);
        Assert.Empty(sut.EmailErrorText);
        _serviceMock.Verify(s => s.ValidateEmail(It.IsAny<string>()), Times.Never);
    }

    // ── Save safety net ─────────────────────────────────────────────────────

    [Fact]
    // [AC] R4: Save re-runs ALL field validators as the final safety net, not just the first invalid one.
    public async Task SaveCommand_MultipleInvalidFields_SetsHasErrorOnAllOfThem()
    {
        var sut = CreateSut();
        sut.CompleteHydration();
        sut.PersonName = "A";
        sut.SelectedBirthDay = 15;
        sut.PersonEmail = "notanemail";

        _serviceMock.Setup(s => s.ValidateNameInput("A")).Returns((false, "Name too short. Minimum 2 characters."));
        _serviceMock.Setup(s => s.ValidateBirthday(15, null)).Returns((false, "Select both day and month"));
        _serviceMock.Setup(s => s.ValidateEmail("notanemail")).Returns((false, "Invalid email"));

        await sut.SaveCommand.ExecuteAsync(null);

        Assert.True(sut.NameHasError);
        Assert.True(sut.BirthdayHasError);
        Assert.True(sut.EmailHasError);
        _serviceMock.Verify(s => s.CreatePersonAsync(It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<string>(), default), Times.Never);
    }

    // ── Re-entrancy guard (BUG-049) ────────────────────────────────────────

    [Fact]
    // [AC] BUG-049: a fast double-tap on Save while a save is in flight must not fire the
    // create service call twice (which caused a duplicate "GoToAsync("..")" that overshot the
    // nav stack root).
    public async Task SaveCommand_DoubleInvokedWhileSaving_CallsCreateOnlyOnce()
    {
        var sut = CreateSut();
        sut.CompleteHydration();
        sut.PersonName = "Jane Doe";
        _serviceMock.Setup(s => s.ValidateNameInput("Jane Doe")).Returns((true, ""));
        _serviceMock.Setup(s => s.ValidateBirthday(null, null)).Returns((true, ""));
        _serviceMock.Setup(s => s.ValidateEmail(null)).Returns((true, ""));

        var gate = new TaskCompletionSource<(bool success, string message, Person? person)>();
        _serviceMock.Setup(s => s.CreatePersonAsync("Jane Doe", null, null, null, default)).Returns(gate.Task);

        var firstCall = sut.SaveCommand.ExecuteAsync(null);
        var secondCall = sut.SaveCommand.ExecuteAsync(null);   // simulates the second tap of a double-tap

        gate.SetResult((true, "Singer created", new Person { FullName = "Jane Doe" }));
        await Task.WhenAll(firstCall, secondCall);

        _serviceMock.Verify(s => s.CreatePersonAsync("Jane Doe", null, null, null, default), Times.Once);
    }

    // ── NameOptionSource ──────────────────────────────────────────────────

    [Fact]
    // [AC] REQ-ACF-16: the Person option source returns the search's own result list and passes the request token through; it never reads Suggestions.
    public async Task NameOptionSource_SearchAsync_ReturnsMappedServiceResults_AndPassesToken()
    {
        using var cts = new CancellationTokenSource();
        var person = new Person("John Doe");
        _serviceMock.Setup(s => s.SearchPersonsStartsWithAsync("jo", SearchConstants.MaxSearchResults, cts.Token))
                    .ReturnsAsync(new List<Person> { person });
        var sut = CreateSut();

        var result = await sut.NameOptionSource.SearchAsync("jo", cts.Token);

        var option = Assert.Single(result);
        Assert.Equal("John Doe", option.Headline);
        Assert.Same(person, option.Data);
        Assert.Empty(sut.Suggestions);   // BUG-056: the observable is neither the source nor written
        _serviceMock.Verify(s => s.SearchPersonsStartsWithAsync("jo", SearchConstants.MaxSearchResults, cts.Token), Times.Once);
    }

    [Theory]
    [InlineData("a")]
    [InlineData(" a")]
    [InlineData("a ")]
    // [AC] REQ-ACF-13: below the trimmed minimum query length the option source returns nothing and never calls the service.
    public async Task NameOptionSource_SearchAsync_BelowTrimmedThreshold_ReturnsEmptyAndSkipsService(string term)
    {
        var sut = CreateSut();

        var result = await sut.NameOptionSource.SearchAsync(term, CancellationToken.None);

        Assert.Empty(result);
        _serviceMock.Verify(s => s.SearchPersonsStartsWithAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
