using Microsoft.Extensions.DependencyInjection;
using MyVocaList.Contracts.DTOs.List;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Domain.UnitOfWork;

namespace MyVocaList.Services;

/// <summary>Event CRUD and lifecycle for the queue-management feature.</summary>
public sealed class EventService : IEventService
{
    private const int MaxNameLength = 100;
    private static readonly TimeSpan MinDuration = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan MaxDuration = TimeSpan.FromHours(24);

    private readonly IEventRepository _eventRepository;
    private readonly IQueueEntryRepository _queueEntryRepository;
    private readonly IVenueRepository _venueRepository;
    private readonly IUnitOfWork _uow;
    private readonly ILogger<EventService> _logger;

    // The repositories are injected like VenueService does but never dereferenced: every method
    // resolves them from the unit-of-work scope `sp` (REQ-UOW-28).
    public EventService(
        IEventRepository eventRepository,
        IQueueEntryRepository queueEntryRepository,
        IVenueRepository venueRepository,
        IUnitOfWork uow,
        ILogger<EventService> logger)
    {
        _eventRepository = eventRepository;
        _queueEntryRepository = queueEntryRepository;
        _venueRepository = venueRepository;
        _uow = uow;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<(bool success, string message, Event? entity)> CreateAsync(EventInput input, CancellationToken ct = default)
        => _uow.ExecuteAsync<(bool success, string message, Event? entity)>(async sp =>
        {
            var events = sp.GetRequiredService<IEventRepository>();
            var venues = sp.GetRequiredService<IVenueRepository>();

            var error = await ValidateAsync(input, null, events, venues, ct);
            if (error != null)
                return (false, error, null);

            var now = DateTime.UtcNow;
            var entity = new Event
            {
                Name = input.Name.Trim(),
                VenueId = input.VenueId,
                Venue = null!, // FK only: assigning a detached Venue would make EF try to insert it
                ScheduledStartTime = input.ScheduledStart,
                ScheduledEndTime = input.ScheduledEnd,
                Mode = input.Mode,
                Status = EventStatus.Created,
                CreatedAt = now,
                ModifiedAt = now
            };
            await events.AddAsync(entity, ct);
            return (true, $"Event '{entity.Name}' created", entity);
        }, ct);

    /// <inheritdoc />
    public Task<(bool success, string message, Event? entity)> UpdateAsync(int eventId, EventInput input, CancellationToken ct = default)
        => _uow.ExecuteAsync<(bool success, string message, Event? entity)>(async sp =>
        {
            var events = sp.GetRequiredService<IEventRepository>();
            var venues = sp.GetRequiredService<IVenueRepository>();

            var entity = await events.GetByIdAsync(eventId, ct);
            if (entity == null)
                return (false, "Event not found", null);
            if (entity.Status != EventStatus.Created)
                return (false, "Only a Created event can be edited", null);

            var error = await ValidateAsync(input, eventId, events, venues, ct);
            if (error != null)
                return (false, error, null);

            entity.Name = input.Name.Trim();
            entity.VenueId = input.VenueId;
            entity.ScheduledStartTime = input.ScheduledStart;
            entity.ScheduledEndTime = input.ScheduledEnd;
            entity.Mode = input.Mode;
            entity.ModifiedAt = DateTime.UtcNow;
            await events.UpdateAsync(entity, ct);
            return (true, $"Event '{entity.Name}' updated", entity);
        }, ct);

    /// <inheritdoc />
    public Task<(bool success, string message)> DeleteAsync(int eventId, CancellationToken ct = default)
        => _uow.ExecuteAsync<(bool success, string message)>(async sp =>
        {
            var events = sp.GetRequiredService<IEventRepository>();
            var entries = sp.GetRequiredService<IQueueEntryRepository>();

            var entity = await events.GetByIdAsync(eventId, ct);
            if (entity == null)
                return (false, "Event not found");

            // Status is checked before the entry count: 04a / 04b before 04c.
            switch (entity.Status)
            {
                case EventStatus.Started:
                case EventStatus.Paused:
                    return (false, "End the event before deleting it");
                case EventStatus.Finished:
                    return (false, "A finished event keeps its history and cannot be deleted");
            }

            if (await entries.AnyForEventAsync(eventId, ct))
                return (false, "This event has queue activity and cannot be deleted");

            await events.DeleteAsync(eventId, ct);
            return (true, "Event deleted");
        }, ct);

    /// <inheritdoc />
    public Task<(bool success, string message, Event? entity)> StartAsync(int eventId, CancellationToken ct = default)
        => throw new NotImplementedException(); // T-031

    /// <inheritdoc />
    public Task<(bool success, string message, Event? entity)> PauseAsync(int eventId, CancellationToken ct = default)
        => throw new NotImplementedException(); // T-031

    /// <inheritdoc />
    public Task<(bool success, string message, Event? entity)> ResumeAsync(int eventId, CancellationToken ct = default)
        => throw new NotImplementedException(); // T-031

    /// <inheritdoc />
    public Task<(bool success, string message, Event? entity)> FinishAsync(int eventId, CancellationToken ct = default)
        => throw new NotImplementedException(); // T-031

    /// <inheritdoc />
    public Task<(bool success, string message, Event? entity)> GetAsync(int eventId, CancellationToken ct = default)
        => _uow.ExecuteReadAsync<(bool success, string message, Event? entity)>(async sp =>
        {
            var entity = await sp.GetRequiredService<IEventRepository>().GetByIdAsync(eventId, ct);
            return entity == null ? (false, "Event not found", null) : (true, string.Empty, entity);
        }, ct);

    /// <inheritdoc />
    public Task<(IReadOnlyList<EventListItemDto> items, int totalCount)> GetPagedForListAsync(
        int page, int pageSize, string? searchTerm, CancellationToken ct = default)
        => _uow.ExecuteReadAsync(sp => sp.GetRequiredService<IEventRepository>()
            .GetPagedForListAsync(page, pageSize, searchTerm, ct), ct);

    private static async Task<string?> ValidateAsync(EventInput input, int? excludeEventId,
        IEventRepository events, IVenueRepository venues, CancellationToken ct)
    {
        var name = input.Name?.Trim() ?? string.Empty;
        if (name.Length == 0)
            return "Name is required";
        if (name.Length > MaxNameLength)
            return "Name must be 100 characters or fewer";

        if (await venues.GetByIdAsync(input.VenueId) == null)
            return "Select a venue";

        if (input.ScheduledStart == default || input.ScheduledEnd == default)
            return "Start and end are required";
        var duration = input.ScheduledEnd - input.ScheduledStart;
        if (duration < MinDuration || duration > MaxDuration)
            return "End must be 15 minutes to 24 hours after start";

        if (!Enum.IsDefined(input.Mode))
            return "Select a mode";

        if (await events.NameExistsAtVenueOnDateAsync(name, input.VenueId, input.ScheduledStart, excludeEventId, ct))
            return "An event with this name already exists at this venue on this date";

        return null;
    }
}
