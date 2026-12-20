using MyVocaList.Contracts.Enums;

namespace MyVocaList.Contracts.DTOs.List;

/// <summary>Event list row projection with the number of queue entries (REQ-QUEUE-04).</summary>
public sealed record EventListItemDto(int Id, string Name, string VenueName, DateTime? ScheduledStart, EventStatus Status, QueueMode Mode, int EntryCount);
