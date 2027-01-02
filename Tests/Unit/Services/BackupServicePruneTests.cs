using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Domain.UnitOfWork;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

/// <summary>Snapshot pruning failure handling in <see cref="MyVocaList.Services.BackupService"/>.</summary>
public class BackupServicePruneTests
{
    // Regression: a delete failure was swallowed without a log. It must be logged as a warning
    // and pruning must continue with the next file.
    [Fact]
    public async Task CreateFullBackupAsync_SnapshotDeleteFails_LogsWarningAndContinues()
    {
        var root = Path.Combine(Path.GetTempPath(), $"mvl_prune_{Guid.NewGuid():N}");
        var dbPath = Path.Combine(root, "app.db");
        var undeletable = Path.Combine(root, "locked.db"); // a directory: File.Delete throws on it
        var deletable = Path.Combine(root, "old.db");
        Directory.CreateDirectory(undeletable);
        File.WriteAllText(dbPath, "db");
        File.WriteAllText(deletable, "old");

        var now = DateTime.UtcNow;
        var snapshots = Enumerable.Range(0, 10)
            .Select(i => Snapshot(now.AddMinutes(-i), Path.Combine(root, $"kept{i}.db")))
            .Append(Snapshot(now.AddDays(-1), undeletable))
            .Append(Snapshot(now.AddDays(-2), deletable))
            .ToList();
        var repository = new Mock<IBackupRepository>();
        repository.Setup(r => r.GetRecentAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(snapshots);
        var logger = new Mock<ILogger<MyVocaList.Services.BackupService>>();

        await using var host = UnitOfWorkTestHost.Create(services =>
            services.AddScoped(_ => repository.Object));
        var service = new MyVocaList.Services.BackupService(
            repository.Object, host.Resolve<IUnitOfWork>(), host.Resolve<ITransactionLogWriter>(),
            logger.Object, dbPath, Path.Combine(root, "backups"));

        var result = await service.CreateFullBackupAsync(BackupTrigger.Manual, CancellationToken.None);

        Assert.True(result.Success);
        Assert.False(File.Exists(deletable));
        logger.Verify(l => l.Log(
            LogLevel.Warning,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.Is<Exception>(e => e is UnauthorizedAccessException || e is IOException),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);

        Directory.Delete(root, recursive: true);
    }

    private static BackupHistory Snapshot(DateTime createdAt, string path) => new()
    {
        CreatedAt = createdAt,
        TriggerType = BackupTrigger.Manual,
        BackupType = BackupType.FullSnapshot,
        FilePath = path,
        FileSizeBytes = 1,
        MirrorStatus = MirrorStatus.NotAttempted
    };
}
