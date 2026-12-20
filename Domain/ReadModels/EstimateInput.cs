using MyVocaList.Contracts.Enums;

namespace MyVocaList.Domain.ReadModels;

/// <summary>Pure-function input for the completion estimate.</summary>
public sealed record EstimateInput(EventStatus Status, DateTime? PausedAt, int WaitingCount, bool IsSinging,
    DateTime? SingingStart, int SingingPausedSeconds, IReadOnlyList<int> DoneDurationSeconds);
