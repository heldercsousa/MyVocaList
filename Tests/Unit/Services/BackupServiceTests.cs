using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

public class TransactionLogWriterTests
{
    private readonly string _logDir;

    public TransactionLogWriterTests()
    {
        _logDir = Path.Combine(Path.GetTempPath(), $"mvl_log_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_logDir);
    }

    [Fact]
    // [AC] AppendAsync writes a valid JSON line to the session log file
    public async Task AppendAsync_SingleEntry_WritesJsonLineToFile()
    {
        var writer = new TransactionLogWriter(_logDir);
        var entry = new LogEntry(DateTime.UtcNow, "Create", "Singer", "1", null, "{\"Name\":\"Maria\"}");

        await writer.AppendAsync(entry, CancellationToken.None);

        var lines = await File.ReadAllLinesAsync(writer.CurrentSessionLogPath);
        Assert.Single(lines);
        Assert.Contains("\"op\":\"Create\"", lines[0]);
        Assert.Contains("\"entity\":\"Singer\"", lines[0]);
    }

    [Fact]
    // [AC] PruneLogsOlderThanAsync deletes log files whose last entry is before snapshot timestamp
    public async Task PruneLogsOlderThanAsync_OldFile_Deleted()
    {
        var writer = new TransactionLogWriter(_logDir);
        var oldEntry = new LogEntry(DateTime.UtcNow.AddHours(-2), "Create", "Venue", "1", null, "{}");
        await writer.AppendAsync(oldEntry, CancellationToken.None);
        var logPath = writer.CurrentSessionLogPath;

        // new session = new file name (different timestamp)
        await Task.Delay(1100); // ensure different second for file name
        var freshWriter = new TransactionLogWriter(_logDir);
        await freshWriter.PruneLogsOlderThanAsync(DateTime.UtcNow.AddHours(-1), CancellationToken.None);

        Assert.False(File.Exists(logPath));
    }
}

public class BackupServiceTests
{
    private readonly Mock<IBackupRepository> _repoMock = new();
    private readonly Mock<ITransactionLogWriter> _logWriterMock = new();
    private readonly Mock<ILogger<BackupService>> _loggerMock = new();
    private readonly string _backupDir;
    private readonly string _dbPath;

    public BackupServiceTests()
    {
        _backupDir = Path.Combine(Path.GetTempPath(), $"mvl_bkp_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_backupDir);
        _dbPath = Path.Combine(_backupDir, "MyVocaList.db");
        File.WriteAllText(_dbPath, "fake-db-content");
    }

    // The service now takes IUnitOfWork; PassthroughUnitOfWork runs each wrapped body inline
    // against this same mock, so every existing assertion keeps its original meaning
    // (`plan.md` Task 4.5).
    private BackupService CreateSut() =>
        new(_repoMock.Object, PassthroughUnitOfWork.Over(_repoMock), _logWriterMock.Object, _loggerMock.Object, _dbPath, _backupDir);

    [Fact]
    // [AC] CreateFullBackupAsync creates a snapshot file and records history
    public async Task CreateFullBackupAsync_ValidDb_CreatesFileAndRecordsHistory()
    {
        _repoMock.Setup(r => r.AddAsync(It.IsAny<BackupHistory>(), It.IsAny<CancellationToken>()))
                 .Returns(Task.CompletedTask);
        _repoMock.Setup(r => r.GetRecentAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new List<BackupHistory>());
        _logWriterMock.Setup(l => l.PruneLogsOlderThanAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                      .Returns(Task.CompletedTask);
        var sut = CreateSut();

        var result = await sut.CreateFullBackupAsync(BackupTrigger.Manual, CancellationToken.None);

        Assert.True(result.Success);
        Assert.NotNull(result.FilePath);
        Assert.True(File.Exists(result.FilePath));
        _repoMock.Verify(r => r.AddAsync(It.Is<BackupHistory>(h =>
            h.TriggerType == BackupTrigger.Manual &&
            h.BackupType == BackupType.FullSnapshot), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    // [AC] HasRecentBackupAsync is true only when the latest snapshot is within 24 hours; no snapshot is false
    [InlineData(2.0, true)]
    [InlineData(25.0, false)]
    [InlineData(null, false)]
    public async Task HasRecentBackupAsync_LatestSnapshotAge_DecidesWithin24Hours(double? hoursAgo, bool expected)
    {
        var latest = hoursAgo is { } h ? new BackupHistory { CreatedAt = DateTime.UtcNow.AddHours(-h) } : null;
        _repoMock.Setup(r => r.GetLatestSnapshotAsync(It.IsAny<CancellationToken>()))
                 .ReturnsAsync(latest);
        var sut = CreateSut();

        var result = await sut.HasRecentBackupAsync(CancellationToken.None);

        Assert.Equal(expected, result);
    }
}
