using MyVocaList.Domain.Entities;

namespace MyVocaList.Domain.RepositoryInterface;

/// <summary>Persistence operations for queue entries of the queue-management feature.</summary>
public interface IQueueEntryRepository
{
    Task<QueueEntry?> GetByIdAsync(int entryId, CancellationToken ct = default);

    /// <summary>All entries of an event ordered by Position, with Person, Song and Song.OriginalArtist.</summary>
    Task<IReadOnlyList<QueueEntry>> GetByEventAsync(int eventId, CancellationToken ct = default);

    Task<bool> AnyForEventAsync(int eventId, CancellationToken ct = default);

    Task<bool> AnyForPersonAsync(int personId, CancellationToken ct = default);

    /// <summary>Highest Round of the person in the event over ALL statuses; 0 when none.</summary>
    Task<int> GetMaxRoundAsync(int eventId, int personId, CancellationToken ct = default);

    Task<QueueEntry> AddAsync(QueueEntry entry, CancellationToken ct = default);

    /// <summary>Marks the entries modified and sets ModifiedAt; persisted by the unit of work.</summary>
    Task UpdateRangeAsync(IEnumerable<QueueEntry> entries, CancellationToken ct = default);

    /// <summary>Removes entries by id; used only by Undo of an Add.</summary>
    Task DeleteRangeAsync(IEnumerable<int> entryIds, CancellationToken ct = default);

    /// <summary>Video id for a song: latest LastUsedAt (never used last), then PlayCount, then AddedAt. Read-only.</summary>
    Task<string?> PickVideoIdAsync(int songId, CancellationToken ct = default);
}
