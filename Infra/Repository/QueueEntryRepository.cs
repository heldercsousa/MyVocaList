using Microsoft.EntityFrameworkCore;
using MyVocaList.Domain.Entities;
using MyVocaList.Domain.RepositoryInterface;

namespace MyVocaList.Infra.Repository;

/// <inheritdoc cref="IQueueEntryRepository" />
public class QueueEntryRepository(AppDbContext context) : IQueueEntryRepository
{
    private readonly AppDbContext _context = context;

    /// <inheritdoc />
    public async Task<QueueEntry?> GetByIdAsync(int entryId, CancellationToken ct = default) =>
        await _context.QueueEntries.AsNoTracking().FirstOrDefaultAsync(e => e.Id == entryId, ct);

    /// <inheritdoc />
    public async Task<IReadOnlyList<QueueEntry>> GetByEventAsync(int eventId, CancellationToken ct = default) =>
        await _context.QueueEntries.AsNoTracking()
            .Include(e => e.Person)
            .Include(e => e.Song).ThenInclude(s => s!.OriginalArtist)
            .Where(e => e.EventId == eventId)
            .OrderBy(e => e.Position)
            .ToListAsync(ct);

    /// <inheritdoc />
    public Task<bool> AnyForEventAsync(int eventId, CancellationToken ct = default) =>
        _context.QueueEntries.AsNoTracking().AnyAsync(e => e.EventId == eventId, ct);

    /// <inheritdoc />
    public Task<bool> AnyForPersonAsync(int personId, CancellationToken ct = default) =>
        _context.QueueEntries.AsNoTracking().AnyAsync(e => e.PersonId == personId, ct);

    /// <inheritdoc />
    public async Task<int> GetMaxRoundAsync(int eventId, int personId, CancellationToken ct = default) =>
        await _context.QueueEntries.AsNoTracking()
            .Where(e => e.EventId == eventId && e.PersonId == personId)
            .Select(e => (int?)e.Round)
            .MaxAsync(ct) ?? 0;

    /// <inheritdoc />
    public Task<QueueEntry> AddAsync(QueueEntry entry, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var now = DateTime.UtcNow;
        entry.CreatedAt = now;
        entry.ModifiedAt = now;
        // Entry(...).State avoids attaching the navigation graph.
        _context.Entry(entry).State = EntityState.Added;
        return Task.FromResult(entry);
    }

    /// <inheritdoc />
    public Task UpdateRangeAsync(IEnumerable<QueueEntry> entries, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var now = DateTime.UtcNow;
        foreach (var entry in entries)
        {
            entry.ModifiedAt = now;
            _context.Entry(entry).State = EntityState.Modified;
        }
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async Task DeleteRangeAsync(IEnumerable<int> entryIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(entryIds);
        var ids = entryIds.ToList();
        var tracked = await _context.QueueEntries.AsTracking().Where(e => ids.Contains(e.Id)).ToListAsync(ct);
        _context.QueueEntries.RemoveRange(tracked);
    }

    /// <inheritdoc />
    public async Task<string?> PickVideoIdAsync(int songId, CancellationToken ct = default) =>
        await _context.SongKaraokeUrls.AsNoTracking()
            .Where(u => u.SongId == songId)
            .OrderByDescending(u => u.LastUsedAt.HasValue)
            .ThenByDescending(u => u.LastUsedAt)
            .ThenByDescending(u => u.PlayCount)
            .ThenByDescending(u => u.AddedAt)
            .Select(u => u.VideoId)
            .FirstOrDefaultAsync(ct);
}
