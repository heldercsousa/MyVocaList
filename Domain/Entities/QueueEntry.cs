namespace MyVocaList.Domain.Entities;

using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entity;

public class QueueEntry
{
    public int Id { get; set; }

    public int EventId { get; set; }

    public int PersonId { get; set; }

    public int? SongId { get; set; }

    public int Position { get; set; }

    public QueueEntryStatus Status { get; set; }

    public DateTime? PerformanceStartTime { get; set; }

    public DateTime? PerformanceEndTime { get; set; }

    public int Round { get; set; } = 1;

    public bool IsReady { get; set; }

    public int PerformancePausedSeconds { get; set; }

    public int? PerformanceDurationSeconds { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime ModifiedAt { get; set; }

    // Navigation properties
    public required virtual Event Event { get; set; }

    public required virtual Person Person { get; set; }

    public virtual Song? Song { get; set; }
}
