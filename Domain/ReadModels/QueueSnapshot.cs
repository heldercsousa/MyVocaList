using MyVocaList.Contracts.Enums;

namespace MyVocaList.Domain.ReadModels;

/// <summary>Read model of the live queue for one event.</summary>
public sealed record QueueSnapshot(
    int EventId, EventStatus Status, int Round, QueueEntryView? NowSinging,
    IReadOnlyList<QueueEntryView> Waiting, IReadOnlyList<QueueEntryView> Done, IReadOnlyList<QueueEntryView> Absent,
    int WaitingCount, int DoneCount, int AbsentCount, TimeSpan Elapsed, DateTime? EstimatedCompletion, bool CanUndo);
