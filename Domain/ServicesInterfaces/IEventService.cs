using MyVocaList.Contracts.DTOs.List;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;

namespace MyVocaList.Domain.ServicesInterfaces;

/// <summary>Event CRUD and lifecycle for the queue-management feature.</summary>
public interface IEventService
{
    Task<(bool success, string message, Event? entity)> CreateAsync(EventInput input, CancellationToken ct = default);
    Task<(bool success, string message, Event? entity)> UpdateAsync(int eventId, EventInput input, CancellationToken ct = default);

    /// <summary>REQ-04, 04a, 04b, 04c: refuses unless Created with zero entries.</summary>
    Task<(bool success, string message)> DeleteAsync(int eventId, CancellationToken ct = default);
    Task<(bool success, string message, Event? entity)> StartAsync(int eventId, CancellationToken ct = default);
    Task<(bool success, string message, Event? entity)> PauseAsync(int eventId, CancellationToken ct = default);
    Task<(bool success, string message, Event? entity)> ResumeAsync(int eventId, CancellationToken ct = default);
    Task<(bool success, string message, Event? entity)> FinishAsync(int eventId, CancellationToken ct = default);
    Task<(bool success, string message, Event? entity)> GetAsync(int eventId, CancellationToken ct = default);

    /// <summary>REQ-01, 04d: newest scheduled start first; items carry EntryCount; delegates to the repository.</summary>
    Task<(IReadOnlyList<EventListItemDto> items, int totalCount)> GetPagedForListAsync(int page, int pageSize, string? searchTerm, CancellationToken ct = default);
}

public sealed record EventInput(string Name, int VenueId, DateTime ScheduledStart, DateTime ScheduledEnd, QueueMode Mode);
