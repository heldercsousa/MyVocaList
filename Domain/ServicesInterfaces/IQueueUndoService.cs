using MyVocaList.Domain.Entities;
using MyVocaList.Domain.ReadModels;

namespace MyVocaList.Domain.ServicesInterfaces;

/// <summary>Captures and reverts the last queue action per event.</summary>
public interface IQueueUndoService
{
    void Capture(int eventId, UndoActionKind kind, IReadOnlyList<QueueEntry> before,
                 IReadOnlyList<int>? createdEntryIds = null, bool extendsPrevious = false);
    bool CanUndo(int eventId);
    Task<(bool success, string message)> UndoAsync(int eventId, CancellationToken ct = default);
    void Clear(int eventId);
}
