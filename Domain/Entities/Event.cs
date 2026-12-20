namespace MyVocaList.Domain.Entities;

using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.Interfaces;

public class Event : IAggregateRoot
{
    public int Id { get; set; }

    public int VenueId { get; set; }

    public required string Name { get; set; }

    public DateTime? ScheduledStartTime { get; set; }

    public DateTime? ScheduledEndTime { get; set; }

    public DateTime? ActualStartTime { get; set; }

    public DateTime? ActualEndTime { get; set; }

    public EventStatus Status { get; set; }

    public QueueMode Mode { get; set; } = QueueMode.MechanicalKaraoke;

    public DateTime? PausedAt { get; set; }

    public int AccumulatedPausedSeconds { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime ModifiedAt { get; set; }

    // Navigation properties
    public required virtual Venue Venue { get; set; }

    public virtual ICollection<QueueEntry> QueueEntries { get; set; } = [];
}
