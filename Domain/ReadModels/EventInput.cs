using MyVocaList.Contracts.Enums;

namespace MyVocaList.Domain.ReadModels;

/// <summary>Input for creating or editing a queue event.</summary>
public sealed record EventInput(string Name, int VenueId, DateTime ScheduledStart, DateTime ScheduledEnd, QueueMode Mode);
