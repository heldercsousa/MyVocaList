using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

public class PersonServiceQueueGuardTests
{
    private readonly Mock<IPersonRepository> _repoMock = new();
    private readonly Mock<IQueueEntryRepository> _queueRepoMock = new();
    private readonly Mock<ILogger<PersonService>> _loggerMock = new();

    private PersonService CreateSut() => new(
        _repoMock.Object,
        PassthroughUnitOfWork.Over(_repoMock, _queueRepoMock),
        _loggerMock.Object);

    [Fact]
    // [AC] REQ-QUEUE-52: a singer with queue history cannot be deleted; nobody in the batch is deleted.
    public async Task DeletePersonsAsync_PersonWithQueueEntry_FailsNamingPersonAndDeletesNobody()
    {
        var first = new Person("Alice") { Id = 1 };
        var second = new Person("Bob") { Id = 2 };
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(first);
        _repoMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(second);
        _queueRepoMock.Setup(r => r.AnyForPersonAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _queueRepoMock.Setup(r => r.AnyForPersonAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var (success, message) = await CreateSut().DeletePersonsAsync(new[] { 1, 2 });

        Assert.False(success);
        Assert.Equal("Bob has queue history and cannot be deleted", message);
        _repoMock.Verify(r => r.DeleteAsync(It.IsAny<Person>()), Times.Never);
    }

    [Fact]
    // [AC] REQ-QUEUE-52: with no queue history the deletion proceeds as before.
    public async Task DeletePersonsAsync_NoQueueHistory_Deletes()
    {
        var person = new Person("Alice") { Id = 1 };
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(person);
        _queueRepoMock.Setup(r => r.AnyForPersonAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var (success, _) = await CreateSut().DeletePersonsAsync(new[] { 1 });

        Assert.True(success);
        _repoMock.Verify(r => r.DeleteAsync(person), Times.Once);
    }

    [Fact]
    // [AC] REQ-QUEUE-55: deleting a person never touches participation counters.
    public async Task DeletePersonsAsync_DoesNotIncrementParticipationsers()
    {
        var person = new Person("Alice") { Id = 1, Participations = 3 };
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(person);
        _queueRepoMock.Setup(r => r.AnyForPersonAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        await CreateSut().DeletePersonsAsync(new[] { 1 });

        Assert.Equal(3, person.Participations);
        _repoMock.Verify(r => r.UpdateAsync(It.IsAny<Person>()), Times.Never);
    }
}
