using Microsoft.EntityFrameworkCore;
using MyVocaList.Contracts.DTOs.List;
using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Infra.Collation;

namespace MyVocaList.Infra.Repository;

/// <inheritdoc />
public class EventRepository(AppDbContext context) : IEventRepository
{
    private readonly AppDbContext _context = context;

    /// <inheritdoc />
    public Task<Event?> GetByIdAsync(int id, CancellationToken ct = default) =>
        _context.QueueManagementEvents.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<EventListItemDto> items, int totalCount)> GetPagedForListAsync(int page, int pageSize, string? searchTerm, CancellationToken ct = default)
    {
        var query = _context.QueueManagementEvents.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = "%" + searchTerm.Trim() + "%";
            query = query.Where(e => EF.Functions.Like(
                EF.Functions.Collate(e.Name, CollationConstants.Default),
                EF.Functions.Collate(pattern, CollationConstants.Default)));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(e => e.ScheduledStartTime)
            .ThenByDescending(e => e.Id)
            .Skip(Math.Max(page - 1, 0) * pageSize)
            .Take(pageSize)
            .Select(e => new EventListItemDto(e.Id, e.Name, e.Venue.Name, e.ScheduledStartTime, e.Status, e.Mode, e.QueueEntries.Count))
            .ToListAsync(ct);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<Event> AddAsync(Event e, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        e.CreatedAt = now;
        e.ModifiedAt = now;
        e.Venue = null!;
        _context.QueueManagementEvents.Add(e);
        await _context.SaveChangesAsync(ct);
        return e;
    }

    /// <inheritdoc />
    public async Task UpdateAsync(Event e, CancellationToken ct = default)
    {
        e.ModifiedAt = DateTime.UtcNow;
        e.Venue = null!;
        _context.QueueManagementEvents.Update(e);
        await _context.SaveChangesAsync(ct);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(int id, CancellationToken ct = default) =>
        await _context.QueueManagementEvents.Where(e => e.Id == id).ExecuteDeleteAsync(ct);

    /// <inheritdoc />
    public Task<bool> NameExistsAtVenueOnDateAsync(string name, int venueId, DateTime scheduledStart, int? excludeEventId, CancellationToken ct = default)
    {
        var dayStart = scheduledStart.Date;
        var dayEnd = dayStart.AddDays(1);
        var trimmed = name.Trim();
        return _context.QueueManagementEvents.AsNoTracking().AnyAsync(e =>
            e.VenueId == venueId
            && e.ScheduledStartTime >= dayStart && e.ScheduledStartTime < dayEnd
            && (excludeEventId == null || e.Id != excludeEventId)
            && EF.Functions.Collate(e.Name, CollationConstants.Default) == EF.Functions.Collate(trimmed, CollationConstants.Default), ct);
    }

    /// <inheritdoc />
    public async Task<bool> StartIfNoneRunningAsync(int eventId, DateTime now, CancellationToken ct = default)
    {
        await using var tx = await _context.Database.BeginTransactionAsync(ct);
        var anyRunning = await _context.QueueManagementEvents.AsNoTracking()
            .AnyAsync(e => e.Id != eventId && (e.Status == EventStatus.Started || e.Status == EventStatus.Paused), ct);
        if (anyRunning)
        {
            return false;
        }

        var updated = await _context.QueueManagementEvents.Where(e => e.Id == eventId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.Status, EventStatus.Started)
                .SetProperty(e => e.ActualStartTime, now)
                .SetProperty(e => e.ModifiedAt, now), ct);
        await tx.CommitAsync(ct);
        return updated > 0;
    }
}
