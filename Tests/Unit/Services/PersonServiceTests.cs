using MyVocaList.Domain.Exceptions;
using MyVocaList.Extensions.Strings;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

public class PersonServiceTests
{
    private readonly Mock<IPersonRepository> _repoMock = new();
    private readonly Mock<ILogger<PersonService>> _loggerMock = new();

    // The service now takes IUnitOfWork; PassthroughUnitOfWork runs each wrapped body inline
    // against this same mock, so every existing assertion keeps its original meaning
    // (`plan.md` Task 4.2).
    private PersonService CreateSut() => new(
        _repoMock.Object,
        PassthroughUnitOfWork.Over(_repoMock),
        _loggerMock.Object);

    // ── GetCharacterCounterInfo ────────────────────────────────────────────────

    // [AC] Counter threshold alignment (Form Validation Standard): the counter reports an error.
    // It reports an error only when ValidateNameInput would reject the same length: 200 is valid, 201 is not.
    [Theory]
    [InlineData(200, false)]
    [InlineData(201, true)]
    public void GetCharacterCounterInfo_ErrorOnlyAboveMaxLength(int length, bool expectedError)
    {
        var (_, _, isError) = CreateSut().GetCharacterCounterInfo(length);

        Assert.Equal(expectedError, isError);
    }

    // ── ValidateNameInput ──────────────────────────────────────────────────────

    public static TheoryData<string, bool, string> NameRules() => new()
    {
        { "  ", false, "Name is required" },
        { "A", false, "2 characters" },
        { "John", false, "last name" },
        { "John A", false, "Last name" },
        { "Jo " + new string('x', 200), false, "" },
        { "John Doe", true, "" },
    };

    [Theory]
    [MemberData(nameof(NameRules))]
    public void ValidateNameInput_RejectsOrAcceptsByRule(string name, bool expectedValid, string messageFragment)
    {
        var (isValid, message) = CreateSut().ValidateNameInput(name);

        Assert.Equal(expectedValid, isValid);
        if (expectedValid)
        {
            Assert.Equal("", message);
            return;
        }
        Assert.NotEmpty(message);
        if (messageFragment.Length > 0)
            Assert.Contains(messageFragment, message, StringComparison.OrdinalIgnoreCase);
    }

    // ── ValidateBirthday ──────────────────────────────────────────────────────

    public static TheoryData<int?, int?, bool, string> BirthdayRules() => new()
    {
        { null, null, true, "" },
        { 15, null, false, "Select both day and month" },
        { null, 3, false, "Select both day and month" },
        { 15, 0, false, "Month must be between 1 and 12" },
        { 15, 13, false, "Month must be between 1 and 12" },
        { 0, 1, false, "Invalid date for this month" },
        { 32, 1, false, "Invalid date for this month" },
        { 31, 4, false, "Invalid date for this month" },
        { 29, 2, true, "" },
        { 30, 2, false, "Invalid date for this month" },
        { 15, 3, true, "" },
    };

    // [AC] REQ-BDAY-05: the birthday rules accept a full valid date or none, and reject partial or impossible dates with a message
    [Theory]
    [MemberData(nameof(BirthdayRules))]
    public void ValidateBirthday_AppliesRules(int? day, int? month, bool expectedValid, string expectedMessage)
    {
        var (isValid, message) = CreateSut().ValidateBirthday(day, month);

        Assert.Equal(expectedValid, isValid);
        Assert.Equal(expectedMessage, message);
    }

    // ── ValidateEmail ─────────────────────────────────────────────────────────

    public static TheoryData<string, bool> EmailRules() => new()
    {
        { "", true },
        { "notanemail", false },
        { "john@example.com", true },
    };

    // An empty email is allowed, a malformed one is rejected with a message, a well-formed one is accepted
    [Theory]
    [MemberData(nameof(EmailRules))]
    public void ValidateEmail_AppliesRules(string email, bool expectedValid)
    {
        var (isValid, message) = CreateSut().ValidateEmail(email);

        Assert.Equal(expectedValid, isValid);
        if (!expectedValid)
            Assert.Contains("Invalid", message, StringComparison.OrdinalIgnoreCase);
    }

    // ── SearchPersonsAsync (BUG-046) ────────────────────────────────────────────

    // [AC] REQ-TRIM-01: whitespace-polluted query produces the same repo call as the clean query
    [Theory]
    [InlineData("  jo")]
    [InlineData("jo ")]
    [InlineData(" jo  hn ")]
    public async Task SearchPersonsAsync_ExtraWhitespace_ForwardsNormalizedTermToRepository(string dirty)
    {
        var expected = dirty.NormalizeSearchQuery();
        _repoMock
            .Setup(r => r.SearchByNameStartsWithAsync(expected, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Person>())
            .Verifiable();

        await CreateSut().SearchPersonsAsync(dirty);

        _repoMock.Verify(); // fails before fix: repo receives the raw dirty term
    }

    // [AC] REQ-TRIM-04: query that normalizes below min length returns empty WITHOUT hitting the repo
    [Theory]
    [InlineData(" a ")]
    [InlineData("  ")]
    [InlineData(null)]
    public async Task SearchPersonsAsync_NormalizesBelowMinLength_ReturnsEmptyWithoutRepositoryCall(string dirty)
    {
        var result = await CreateSut().SearchPersonsAsync(dirty);

        Assert.Empty(result);
        _repoMock.Verify(
            r => r.SearchByNameStartsWithAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // ── SearchPersonsStartsWithAsync (BUG-046) ──────────────────────────────────

    // [AC] REQ-TRIM-01: whitespace-polluted query produces the same repo call as the clean query
    [Theory]
    [InlineData("  jo")]
    [InlineData("jo ")]
    [InlineData(" jo  hn ")]
    public async Task SearchPersonsStartsWithAsync_ExtraWhitespace_ForwardsNormalizedTermToRepository(string dirty)
    {
        var expected = dirty.NormalizeSearchQuery();
        _repoMock
            .Setup(r => r.SearchByNameStartsWithAsync(expected, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Person>())
            .Verifiable();

        await CreateSut().SearchPersonsStartsWithAsync(dirty);

        _repoMock.Verify(); // fails before fix: repo receives the raw dirty term
    }

    // [AC] REQ-TRIM-04: query that normalizes below min length returns empty WITHOUT hitting the repo
    [Theory]
    [InlineData(" a ")]
    [InlineData("  ")]
    [InlineData(null)]
    public async Task SearchPersonsStartsWithAsync_NormalizesBelowMinLength_ReturnsEmptyWithoutRepositoryCall(string dirty)
    {
        var result = await CreateSut().SearchPersonsStartsWithAsync(dirty);

        Assert.Empty(result);
        _repoMock.Verify(
            r => r.SearchByNameStartsWithAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // ── GetPagedPersonsForListAsync ───────────────────────────────────────────

    [Fact]
    public async Task GetPagedPersonsForListAsync_WithPersons_ReturnsMappedDtos()
    {
        var persons = new List<Person>
        {
            new("John Doe") { BirthDay = 15, BirthMonth = 3, Email = "john@example.com", Participations = 3, Absences = 1 }
        };
        _repoMock.Setup(r => r.GetPagedAsync(1, 20, null, default))
                 .ReturnsAsync((persons.AsEnumerable(), 1));

        var (items, totalCount) = await CreateSut().GetPagedPersonsForListAsync(1, 20);

        Assert.Equal(1, totalCount);
        var dto = Assert.Single(items);
        Assert.Equal("John Doe", dto.FullName);
        Assert.Equal(15, dto.BirthDay);
        Assert.Equal(3, dto.BirthMonth);
        Assert.Equal("john@example.com", dto.Email);
        Assert.Equal(3, dto.Participations);
    }

    // [AC] REQ-TRIM-03: list search term with extra whitespace is normalized before hitting the repository
    [Fact]
    public async Task GetPagedPersonsForListAsync_ExtraWhitespaceQuery_ForwardsNormalizedTermToRepository()
    {
        _repoMock.Setup(r => r.GetPagedAsync(1, 20, "jo hn", default))
                 .ReturnsAsync((Enumerable.Empty<Person>(), 0))
                 .Verifiable();

        await CreateSut().GetPagedPersonsForListAsync(1, 20, " jo  hn ");

        _repoMock.Verify();
    }

    // ── UpdatePersonAsync ─────────────────────────────────────────────────────

    [Fact]
    public async Task UpdatePersonAsync_PersonNotFound_ReturnsFalse()
    {
        _repoMock.Setup(r => r.GetByIdAsync(99))
                 .ReturnsAsync((Person)null);

        var (success, message) = await CreateSut().UpdatePersonAsync(99, "John Doe", null, null, null);

        Assert.False(success);
        Assert.NotEmpty(message);
    }

    [Fact]
    public async Task UpdatePersonAsync_InvalidName_ReturnsFalse()
    {
        var person = new Person("Old Name");
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(person);

        var (success, _) = await CreateSut().UpdatePersonAsync(1, "A", null, null, null);   // too short

        Assert.False(success);
    }

    [Fact]
    public async Task UpdatePersonAsync_EmailTakenByOther_ReturnsFalse()
    {
        var person = new Person("John Doe");
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(person);
        _repoMock.Setup(r => r.IsEmailTakenAsync("taken@example.com", 1, default))
                 .ReturnsAsync(true);

        var (success, message) = await CreateSut().UpdatePersonAsync(1, "John Doe", null, null, "taken@example.com");

        Assert.False(success);
        Assert.Contains("Email", message, StringComparison.OrdinalIgnoreCase);
    }

    // [AC] REQ-BDAY-05: a one-sided birthday is rejected on update and nothing is saved
    [Fact]
    public async Task UpdatePersonAsync_DayWithoutMonth_ReturnsSelectBothAndDoesNotSave()
    {
        var (success, message) = await CreateSut().UpdatePersonAsync(1, "John Doe", 15, null, null);

        Assert.False(success);
        Assert.Equal("Select both day and month", message);
        _repoMock.Verify(r => r.UpdateAsync(It.IsAny<Person>()), Times.Never);
    }

    // [AC] REQ-BDAY-07: the service assigns the day and month to the entity on update
    [Fact]
    public async Task UpdatePersonAsync_ValidBirthday_AssignsDayAndMonth()
    {
        var person = new Person("Old Name");
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(person);

        var (success, message) = await CreateSut().UpdatePersonAsync(1, "John Doe", 15, 3, null);

        Assert.True(success);
        Assert.Contains("updated", message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(15, person.BirthDay);
        Assert.Equal(3, person.BirthMonth);
    }

    // [AC] REQ-BDAY-07: the service assigns the day and month to the new entity on create
    [Fact]
    public async Task CreatePersonAsync_ValidBirthday_StoresDayAndMonth()
    {
        var (success, _, person) = await CreateSut().CreatePersonAsync("John Doe", 15, 3, null);

        Assert.True(success);
        Assert.NotNull(person);
        Assert.Equal(15, person!.BirthDay);
        Assert.Equal(3, person.BirthMonth);
    }

    // [AC] REQ-BDAY-05: a one-sided birthday is rejected on create and nothing is saved
    [Fact]
    public async Task CreatePersonAsync_MonthWithoutDay_ReturnsSelectBothAndDoesNotSave()
    {
        var (success, message, person) = await CreateSut().CreatePersonAsync("John Doe", null, 3, null);

        Assert.False(success);
        Assert.Equal("Select both day and month", message);
        Assert.Null(person);
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Person>()), Times.Never);
    }

    // [AC] REQ-DUP-01: an identity that already exists is rejected on create, the tuple carries the duplicate message, nothing is saved
    [Fact]
    public async Task CreatePersonAsync_IdentityExists_ReturnsDuplicateMessage()
    {
        _repoMock.Setup(r => r.IdentityExistsAsync(
                It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<int?>(),
                It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var (success, message, person) = await CreateSut().CreatePersonAsync("John Doe", 15, 3, "john@example.com");

        Assert.False(success);
        Assert.Equal("This singer is already registered.", message);
        Assert.Null(person);
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Person>()), Times.Never);
    }

    // [AC] REQ-DUP-12: a name-only singer is accepted on create when no other singer has the same name
    [Fact]
    public async Task CreatePersonAsync_NameOnlyNoNamesake_Saves()
    {
        var (success, _, person) = await CreateSut().CreatePersonAsync("John Doe", null, null, null);

        Assert.True(success);
        Assert.NotNull(person);
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Person>()), Times.Once);
    }

    public static TheoryData<string?, bool> NameOnlyCreateRefusals() => new()
    {
        { null, false },
        { null, true },
        { "   ", false },
    };

    // [AC] REQ-DUP-13: a name-only create is refused when another singer has the same name, nothing is saved
    [Theory]
    [MemberData(nameof(NameOnlyCreateRefusals))]
    public async Task CreatePersonAsync_NameOnlyWithNamesake_ReturnsNamesakeMessageAndDoesNotSave(string? email, bool identityExists)
    {
        _repoMock.Setup(r => r.SameNameExistsAsync("John Doe", It.IsAny<int?>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repoMock.Setup(r => r.IdentityExistsAsync(
                It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<int?>(),
                It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(identityExists);

        var (success, message, person) = await CreateSut().CreatePersonAsync("John Doe", null, null, email);

        Assert.False(success);
        Assert.Equal("Another singer has this name. Enter an email or a birthday to save a new one.", message);
        Assert.Null(person);
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Person>()), Times.Never);
    }

    // [AC] REQ-DUP-13: a singer with an email is not name-only, so a namesake does not block the create (the identity rule still applies)
    [Fact]
    public async Task CreatePersonAsync_WithEmailAndNamesake_DoesNotCheckNamesakeRule()
    {
        var (success, _, _) = await CreateSut().CreatePersonAsync("John Doe", null, null, "john@example.com");

        Assert.True(success);
        _repoMock.Verify(r => r.SameNameExistsAsync(It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    public static TheoryData<string, string?> NameOnlyOldRecords() => new()
    {
        { "Old Name", null },
        { "John Doe", "john@example.com" },
    };

    // [AC] REQ-DUP-13: an update that would make a singer name-only while another singer has the name is refused, nothing is saved
    [Theory]
    [MemberData(nameof(NameOnlyOldRecords))]
    public async Task UpdatePersonAsync_NameOnlyWouldDuplicateNamesake_ReturnsNamesakeMessageAndDoesNotSave(string oldName, string? oldEmail)
    {
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new Person(oldName) { Email = oldEmail });
        _repoMock.Setup(r => r.SameNameExistsAsync("John Doe", 1, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var (success, message) = await CreateSut().UpdatePersonAsync(1, "John Doe", null, null, null);

        Assert.False(success);
        Assert.Equal("Another singer has this name. Enter an email or a birthday to save a new one.", message);
        _repoMock.Verify(r => r.UpdateAsync(It.IsAny<Person>()), Times.Never);
    }

    // [AC] REQ-DUP-13: an already name-only singer, saved with the same name, is not blocked (old records are never locked)
    [Fact]
    public async Task UpdatePersonAsync_AlreadyNameOnlyUnchangedName_SavesWithoutNamesakeCheck()
    {
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new Person("John Doe"));
        _repoMock.Setup(r => r.SameNameExistsAsync("John Doe", It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var (success, _) = await CreateSut().UpdatePersonAsync(1, "John Doe", null, null, null);

        Assert.True(success);
        _repoMock.Verify(r => r.SameNameExistsAsync(It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()), Times.Never);
        _repoMock.Verify(r => r.UpdateAsync(It.IsAny<Person>()), Times.Once);
    }

    // [AC] REQ-DUP-13: the edited singer is not its own namesake (the check excludes its id)
    [Fact]
    public async Task UpdatePersonAsync_NameOnlyRenameWithoutOtherNamesake_Saves()
    {
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new Person("Old Name"));
        _repoMock.Setup(r => r.SameNameExistsAsync("John Doe", It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .Returns((string n, int? excludeId, CancellationToken ct) => Task.FromResult(excludeId is null));

        var (success, _) = await CreateSut().UpdatePersonAsync(1, "John Doe", null, null, null);

        Assert.True(success);
        _repoMock.Verify(r => r.UpdateAsync(It.IsAny<Person>()), Times.Once);
    }

    // [AC] REQ-DUP-13a: a name-only form asks the repository to include the exact name-only match in the sheet
    [Fact]
    public async Task GetSameNamePersonsAsync_NameOnly_IncludesIdentityMatch()
    {
        _repoMock.Setup(r => r.CountSameNameAsync("John Doe", null, null, null, null, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _repoMock.Setup(r => r.GetSameNameAsync("John Doe", null, null, null, null, true, 3, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Person("John Doe") { Id = 4 }]);

        var result = await CreateSut().GetSameNamePersonsAsync("John Doe", null, null, null, null);

        Assert.Equal(1, result.TotalCount);
        Assert.Single(result.Matches);
        _repoMock.Verify(r => r.CountSameNameAsync("John Doe", null, null, null, null, true, It.IsAny<CancellationToken>()), Times.Once);
    }

    // [AC] REQ-DUP-09: the sheet lists at most 3 same-name singers and reports the full count
    [Fact]
    public async Task GetSameNamePersonsAsync_MoreThanLimit_ListsThreeAndReportsTotal()
    {
        _repoMock.Setup(r => r.CountSameNameAsync("John Doe", "john@example.com", 15, 3, null, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(4);
        _repoMock.Setup(r => r.GetSameNameAsync("John Doe", "john@example.com", 15, 3, null, false, 3, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Person("John Doe") { Id = 1 }, new Person("John Doe") { Id = 2 }, new Person("John Doe") { Id = 3 }]);

        var result = await CreateSut().GetSameNamePersonsAsync("John Doe", "john@example.com", 15, 3, null);

        Assert.Equal(4, result.TotalCount);
        Assert.Equal(3, result.Matches.Count);
        _repoMock.Verify(r => r.GetSameNameAsync("John Doe", "john@example.com", 15, 3, null, false, 3, It.IsAny<CancellationToken>()), Times.Once);
    }

    // [AC] REQ-DUP-02: another person (not the one being edited) already has the resulting identity; nothing is saved
    [Fact]
    public async Task UpdatePersonAsync_OtherPersonHasIdentity_ReturnsDuplicateMessage()
    {
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new Person("Old Name"));
        _repoMock.Setup(r => r.IdentityExistsAsync(
                It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<int?>(),
                1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var (success, message) = await CreateSut().UpdatePersonAsync(1, "John Doe", 15, 3, "john@example.com");

        Assert.False(success);
        Assert.Equal("This singer is already registered.", message);
        _repoMock.Verify(r => r.UpdateAsync(It.IsAny<Person>()), Times.Never);
    }

    // [AC] REQ-DUP-06: a constraint violation at save time maps to the duplicate tuple instead of throwing
    [Fact]
    public async Task CreatePersonAsync_ConstraintViolationOnSave_ReturnsDuplicateMessage()
    {
        _repoMock.Setup(r => r.AddAsync(It.IsAny<Person>()))
            .ThrowsAsync(new ConstraintViolationException("constraint", new Exception("UNIQUE")));

        var (success, message, person) = await CreateSut().CreatePersonAsync("John Doe", 15, 3, "john@example.com");

        Assert.False(success);
        Assert.Equal("This singer is already registered.", message);
        Assert.Null(person);
    }

    // [AC] REQ-DUP-06: the same mapping on update
    [Fact]
    public async Task UpdatePersonAsync_ConstraintViolationOnSave_ReturnsDuplicateMessage()
    {
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new Person("Old Name"));
        _repoMock.Setup(r => r.UpdateAsync(It.IsAny<Person>()))
            .ThrowsAsync(new ConstraintViolationException("constraint", new Exception("UNIQUE")));

        var (success, message) = await CreateSut().UpdatePersonAsync(1, "John Doe", 15, 3, "john@example.com");

        Assert.False(success);
        Assert.Equal("This singer is already registered.", message);
    }

    // ── DeletePersonsAsync ────────────────────────────────────────────────────

    [Fact]
    public async Task DeletePersonsAsync_ValidIds_DeletesAndReturnsSuccess()
    {
        var p1 = new Person("John Doe");
        var p2 = new Person("Jane Smith");
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(p1);
        _repoMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(p2);
        _repoMock.Setup(r => r.DeleteAsync(It.IsAny<Person>())).Returns(Task.CompletedTask);

        var (success, message) = await CreateSut().DeletePersonsAsync([1, 2]);

        Assert.True(success);
        Assert.Contains("2", message);
    }
}
