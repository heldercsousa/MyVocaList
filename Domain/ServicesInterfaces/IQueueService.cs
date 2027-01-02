using MyVocaList.Domain.Entities;
using MyVocaList.Domain.ReadModels;

namespace MyVocaList.Domain.ServicesInterfaces;

/// <summary>Entry operations of the live queue, addressed by entry id (queue-management design.md).</summary>
public interface IQueueService
{
    Task<(bool success, string message, QueueEntry? entity)> AddSingerAsync(int eventId, int personId, CancellationToken ct = default);
    Task<(bool success, string message, QueueEntry? entity)> AddNewSingerAsync(int eventId, string name, CancellationToken ct = default);
    Task<(bool success, string message, PromotionResult? result)> PromoteNextAsync(int eventId, CancellationToken ct = default);
    Task<(bool success, string message, PromotionResult? result)> FinishSingerAsync(int entryId, CancellationToken ct = default);
    Task<(bool success, string message, PromotionResult? result)> MarkAbsentAsync(int entryId, CancellationToken ct = default);

    /// <summary>The UI passes <paramref name="extendsPrevious"/> true only when the Ready-check sheet was opened by a Finish.</summary>
    Task<(bool success, string message, PromotionResult? result)> MoveToEndOfNext3Async(int entryId, bool extendsPrevious = false, CancellationToken ct = default);
    Task<(bool success, string message, PromotionResult? result)> StartNotReadyAsync(int entryId, bool extendsPrevious = false, CancellationToken ct = default);
    Task<(bool success, string message)> RemoveAsync(int entryId, CancellationToken ct = default);
    Task<(bool success, string message)> MoveAsync(int entryId, int newIndex, CancellationToken ct = default);
    Task<(bool success, string message)> MoveToEndAsync(int entryId, CancellationToken ct = default);
    Task<(bool success, string message)> SetReadyAsync(int entryId, bool isReady, CancellationToken ct = default);
    Task<(bool success, string message)> SetSongAsync(int entryId, int? songId, CancellationToken ct = default);
    Task<QueueSnapshot> GetSnapshotAsync(int eventId, DateTime now, CancellationToken ct = default);
}
