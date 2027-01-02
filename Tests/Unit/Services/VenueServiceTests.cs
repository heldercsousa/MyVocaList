using MyVocaList.Contracts.DTOs.Venues;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

public class VenueServiceTests
{
    private readonly Mock<IVenueRepository> _repoMock = new();
    private readonly Mock<ILogger<VenueService>> _loggerMock = new();

    // The service now takes IUnitOfWork; PassthroughUnitOfWork runs each wrapped body inline
    // against this same mock, so every existing assertion keeps its original meaning
    // (`plan.md` Task 4.4).
    private VenueService CreateSut() => new(
        _repoMock.Object,
        PassthroughUnitOfWork.Over(_repoMock),
        _loggerMock.Object);

    // ── ValidateNameInput ─────────────────────────────────────────────────────

    [Fact]
    public void ValidateNameInput_EmptyName_ReturnsInvalid()
    {
        var sut = CreateSut();

        var (isValid, message) = sut.ValidateNameInput("  ");

        Assert.False(isValid);
        Assert.NotEmpty(message);
    }

    [Fact]
    public void ValidateNameInput_NameTooShort_ReturnsInvalid()
    {
        var sut = CreateSut();

        var (isValid, message) = sut.ValidateNameInput("A");

        Assert.False(isValid);
        Assert.NotEmpty(message);
    }

    [Fact]
    public void ValidateNameInput_NameTooLong_ReturnsInvalid()
    {
        var sut = CreateSut();
        var name = new string('x', 61); // exceeds 60-char limit

        var (isValid, message) = sut.ValidateNameInput(name);

        Assert.False(isValid);
        Assert.NotEmpty(message);
    }

    [Fact]
    public void ValidateNameInput_ValidName_ReturnsValid()
    {
        var sut = CreateSut();

        var (isValid, message) = sut.ValidateNameInput("Jazz Club");

        Assert.True(isValid);
        Assert.Empty(message);
    }

    // ── GetCharacterCounterInfo ───────────────────────────────────────────────

    // [AC] Counter threshold alignment (Form Validation Standard): the counter reports an error only when
    // ValidateNameInput would reject the same length, so 30 and 60 characters (valid) show none and 61 (rejected) does.
    [Theory]
    [InlineData(30, false)]
    [InlineData(60, false)]
    [InlineData(61, true)]
    public void GetCharacterCounterInfo_ErrorOnlyWhenValidatorWouldReject(int length, bool expectedError)
    {
        var sut = CreateSut();

        var (_, _, isError) = sut.GetCharacterCounterInfo(length);

        Assert.Equal(expectedError, isError);
    }

    // ── DeleteVenuesAsync ─────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteVenuesAsync_VenueWithEvents_ReturnsFalseAndDoesNotDelete()
    {
        var venue = new Venue { Id = 1, Name = "Jazz Club" };
        _repoMock.Setup(r => r.GetByIdsWithHasEventsAsync(It.IsAny<IEnumerable<int>>()))
                 .ReturnsAsync([(venue, 2)]); // has 2 events
        var sut = CreateSut();

        var (success, message) = await sut.DeleteVenuesAsync([1]);

        Assert.False(success);
        _repoMock.Verify(r => r.DeleteRangeAsync(It.IsAny<IEnumerable<Venue>>()), Times.Never);
    }

    [Fact]
    public async Task DeleteVenuesAsync_VenueWithNoEvents_ReturnsSuccess()
    {
        var venue = new Venue { Id = 1, Name = "Jazz Club" };
        _repoMock.Setup(r => r.GetByIdsWithHasEventsAsync(It.IsAny<IEnumerable<int>>()))
                 .ReturnsAsync([(venue, 0)]);
        _repoMock.Setup(r => r.DeleteRangeAsync(It.IsAny<IEnumerable<Venue>>())).Returns(Task.CompletedTask);
        var sut = CreateSut();

        var (success, message) = await sut.DeleteVenuesAsync([1]);

        Assert.True(success);
        _repoMock.Verify(r => r.DeleteRangeAsync(It.IsAny<IEnumerable<Venue>>()), Times.Once);
    }

    // ── GetPagedVenuesForListAsync ──────────────────────────────────────────────

    [Fact]
    // [AC] REQ-TRIM-03: search query with extra whitespace reaches the repository normalized
    public async Task GetPagedVenuesForListAsync_QueryWithExtraWhitespace_NormalizesBeforeRepositoryCall()
    {
        string capturedQuery = null;
        _repoMock
            .Setup(r => r.GetPagedWithEventInfoAsync(1, 10, It.IsAny<string>()))
            .Callback<int, int, string>((_, _, query) => capturedQuery = query)
            .ReturnsAsync((new List<(Venue venue, int eventCount)>(), 0));
        var sut = CreateSut();

        await sut.GetPagedVenuesForListAsync(1, 10, " bar  x ");

        Assert.Equal("bar x", capturedQuery);
    }
}
