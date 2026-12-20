using MyVocaList.Contracts.DTOs.List;
using MyVocaList.Domain.Entities;

namespace MyVocaList.Domain.RepositoryInterface;

/// <summary>Repository for queue-management <see cref="Event"/> operations.</summary>
public interface IEventRepository
{
    Task<Event?> GetByIdAsync(int id, CancellationToken ct = default);

    /// <summary>Newest scheduled start first; projects EntryCount.</summary>
    Task<(IReadOnlyList<EventListItemDto> items, int totalCount)> GetPagedForListAsync(int page, int pageSize, string? searchTerm, CancellationToken ct = default);

    Task<Event> AddAsync(Event e, CancellationToken ct = default);

    Task UpdateAsync(Event e, CancellationToken ct = default);

    Task DeleteAsync(int id, CancellationToken ct = default);

    /// <summary>Start-of-day range on the scheduled start plus database collation on the name.</summary>
    Task<bool> NameExistsAtVenueOnDateAsync(string name, int venueId, DateTime scheduledStart, int? excludeEventId, CancellationToken ct = default);

    /// <summary>Starts the event in a transaction; false when another event is Started or Paused.</summary>
    Task<bool> StartIfNoneRunningAsync(int eventId, DateTime now, CancellationToken ct = default);
}
