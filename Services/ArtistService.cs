using Microsoft.Extensions.DependencyInjection;
using MyVocaList.Domain.Constants;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.ReadModels;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.Rules;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Domain.UnitOfWork;
using MyVocaList.Extensions.Strings;

namespace MyVocaList.Services;

public class ArtistService : IArtistService
{
    private readonly IArtistRepository _artistRepository;
    private readonly ISongRepository _songRepository;
    private readonly IUnitOfWork _uow;
    private readonly ILogger<ArtistService> _logger;

    public int MaxInputLength => 60;
    public int ShowCounterAt => 50;

    public ArtistService(
        IArtistRepository artistRepository,
        ISongRepository songRepository,
        IUnitOfWork uow,
        ILogger<ArtistService> logger)
    {
        _artistRepository = artistRepository;
        _songRepository = songRepository;
        _uow = uow;
        _logger = logger;
    }

    /// <inheritdoc />
    public (bool isValid, string message) ValidateNameInput(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return (false, "Artist name is required");

        name = name.Trim();

        if (name.Length > MaxInputLength)
            return (false, $"Name is too long. Maximum {MaxInputLength} characters.");

        return (true, string.Empty);
    }

    /// <inheritdoc />
    public Task<(bool success, string message, Artist? artist)> CreateArtistAsync(
        string name, string? externalId = null, string? externalProvider = null, CancellationToken ct = default)
        => _uow.ExecuteAsync<(bool success, string message, Artist? artist)>(async sp =>
        {
            // REQ-UOW-28: resolved from the lambda's own scope — never the constructor field.
            var artistRepository = sp.GetRequiredService<IArtistRepository>();

            var (isValid, message) = ValidateNameInput(name);
            if (!isValid)
                return (false, message, null);

            // Artist.Name/ExternalId trimming is enforced by the EF Core ValueConverter configured
            // in ArtistConfiguration (design.md § D3) — not here. EF applies the same converter to
            // this WHERE parameter, so an untrimmed check value still matches trimmed stored rows.
            if (await artistRepository.ExistsByNameAsync(name, ct))
                return (false, "An artist with this name already exists", null);

            var artist = new Artist
            {
                Name = name,
                ExternalId = string.IsNullOrWhiteSpace(externalId) ? null : externalId,
                ExternalProvider = string.IsNullOrWhiteSpace(externalProvider) ? null : externalProvider,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await artistRepository.AddAsync(artist, ct);
            // SaveChangesAsync deleted — the single save is owned by IUnitOfWork (REQ-UOW-10).
            return (true, $"Artist '{name.Trim()}' created successfully", artist);
        }, ct);

    /// <inheritdoc />
    public Task<(bool success, string message)> UpdateArtistAsync(
        int id, string name, CancellationToken ct = default)
        => _uow.ExecuteAsync<(bool success, string message)>(async sp =>
        {
            // REQ-UOW-28: resolved from the lambda's own scope — never the constructor field.
            var artistRepository = sp.GetRequiredService<IArtistRepository>();

            var (isValid, message) = ValidateNameInput(name);
            if (!isValid)
                return (false, message);

            var artist = await artistRepository.GetByIdAsync(id, ct);
            if (artist == null)
                return (false, "Artist not found");

            // Artist.Name trimming is enforced by the EF Core ValueConverter configured in
            // ArtistConfiguration (design.md § D3) — not here. EF applies the same converter to
            // this WHERE parameter, so an untrimmed check value still matches trimmed stored rows.
            if (await artistRepository.ExistsByNameAsync(name, id, ct))
                return (false, "An artist with this name already exists");

            artist.Name = name;
            artist.UpdatedAt = DateTime.UtcNow;

            await artistRepository.UpdateAsync(artist, ct);
            // SaveChangesAsync deleted — the single save is owned by IUnitOfWork (REQ-UOW-10).
            return (true, $"Artist updated to '{name.Trim()}'");
        }, ct);

    /// <inheritdoc />
    public Task<Artist?> GetArtistByIdAsync(int id, CancellationToken ct = default)
        => _uow.ExecuteReadAsync<Artist?>(async sp =>
        {
            // REQ-UOW-37: resolved from the lambda's own scope — never the constructor field. The read is
            // untracked through the DbContext-wide QueryTrackingBehavior.NoTracking default.
            var artistRepository = sp.GetRequiredService<IArtistRepository>();
            return await artistRepository.GetByIdAsync(id, ct);
        }, ct);

    /// <inheritdoc />
    public Task<(bool success, string message)> SetArtistImageAsync(
        int id, string? imageReference, CancellationToken ct = default)
    {
        // REQ-PIC-02: pure normalisation stays OUTSIDE the lambda (REQ-UOW-41); an invalid value becomes null.
        var reference = ImageReferenceRules.Normalize(imageReference);

        return _uow.ExecuteAsync<(bool success, string message)>(async sp =>
        {
            // REQ-UOW-28: resolved from the lambda's own scope — never the constructor field.
            var artistRepository = sp.GetRequiredService<IArtistRepository>();

            var artist = await artistRepository.GetByIdAsync(id, ct);
            if (artist == null)
                return (false, "Artist not found");

            // REQ-WIKI-08/10: the credit belongs to the current picture. Removing a credited (automatic)
            // photo declines it; a picture without credit counts as an upload.
            if (artist.ImageUrl != reference)
            {
                if (reference is null && artist.PhotoCredit is not null)
                    artist.PhotoDeclined = true;

                artist.PhotoCredit = null;
                artist.PhotoLicenseUrl = null;
            }

            artist.ImageUrl = reference;
            artist.UpdatedAt = DateTime.UtcNow;

            // Explicit UpdateAsync: GetByIdAsync returns the artist detached (NoTracking default), so the
            // mutation alone would be lost at save time (artwork item T10a, commit 04f0f329).
            await artistRepository.UpdateAsync(artist, ct);
            // SaveChangesAsync deleted — the single save is owned by IUnitOfWork (REQ-UOW-10).
            return (true, reference is null ? "Artist picture removed" : "Artist picture saved");
        }, ct);
    }

    /// <inheritdoc />
    public Task<(bool success, string message)> DeleteArtistsAsync(
        IEnumerable<int> ids, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(ids);

        return _uow.ExecuteAsync<(bool success, string message)>(async sp =>
        {
            // REQ-UOW-28: the repositories are resolved from the lambda's own scope — never the
            // constructor fields. IArtistRepository.DeleteAsync is ExecuteDeleteAsync-based
            // (REQ-UOW-33), so the explicit transaction opened by IUnitOfWork is what makes the
            // bulk delete atomic with the per-id validation above it.
            var artistRepository = sp.GetRequiredService<IArtistRepository>();
            var songRepository = sp.GetRequiredService<ISongRepository>();

            var idList = ids.ToList();
            if (idList.Count == 0)
                return (false, "No artist selected for deletion");

            foreach (var id in idList)
            {
                var artist = await artistRepository.GetByIdAsync(id, ct);
                if (artist == null)
                    continue;

                // REQ-CATPROP-10: only owned songs (Song.ArtistId) block the delete; catalog rows never do —
                // they go with the artist through the Artist -> Catalog cascade.
                var songCount = await songRepository.CountByArtistAsync(id, ct);
                if (songCount > 0)
                    return (false, $"Cannot delete — {artist.Name} owns {songCount} song(s). Delete their songs first.");
            }

            await artistRepository.DeleteAsync(idList, ct);
            return (true, idList.Count == 1 ? "Artist deleted" : $"{idList.Count} artists deleted");
        }, ct);
    }

    /// <inheritdoc />
    public async Task<(IEnumerable<ArtistListItem> items, int totalCount)> GetPagedArtistsForListAsync(
        int pageNumber, int pageSize, string query = null,
        ArtistRoleFilter roleFilter = ArtistRoleFilter.All, CancellationToken ct = default)
    {
        // REQ-UOW-41: validation stays OUTSIDE the lambda — no DI scope for an invalid call.
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageNumber);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize);

        var normalizedQuery = query.NormalizeSearchQuery();

        // [AC] REQ-UOW-40, 42: paged list read scoped through IUnitOfWork.
        return await _uow.ExecuteReadAsync(async sp =>
        {
            // REQ-UOW-37: resolved from the lambda's own scope — never the constructor field.
            var artistRepository = sp.GetRequiredService<IArtistRepository>();
            return await artistRepository.GetPagedAsync(
                pageNumber, pageSize, normalizedQuery, roleFilter, ct);
        }, ct);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ArtistListItem>> SearchArtistsByNameAsync(
        string query, int maxResults = SearchConstants.MaxSearchResults, CancellationToken ct = default)
    {
        var normalized = query.NormalizeSearchQuery();
        // REQ-UOW-41/51: the guard stays OUTSIDE the lambda — a sub-threshold query creates no DI
        // scope and issues no SQL. Threshold raised from IsNullOrWhiteSpace to a minimum-length
        // check (REQ-UOW-51): a local SQLite search below 2 characters matches an unbounded
        // fraction of rows with no discriminating value.
        if (normalized.Length < SearchConstants.MinimumLocalQueryLength)
            return [];

        // [AC] REQ-UOW-40: search read scoped through IUnitOfWork.
        return await _uow.ExecuteReadAsync(async sp =>
        {
            // REQ-UOW-37: resolved from the lambda's own scope — never the constructor field.
            var artistRepository = sp.GetRequiredService<IArtistRepository>();
            return await artistRepository.SearchByNameAsync(normalized, maxResults, ct);
        }, ct);
    }

    /// <inheritdoc />
    public async Task<string> GetDeleteConfirmationAsync(IEnumerable<int> ids, CancellationToken ct = default)
    {
        var idList = ids.ToList();
        // REQ-UOW-41: the single-id branch guard stays OUTSIDE the lambda — the multi-artist path
        // makes no database call and must not create a DI scope.
        if (idList.Count == 1)
        {
            // [AC] REQ-UOW-45: read scoped through IUnitOfWork so a rename committed via
            // ExecuteAsync is visible here — a fresh AppDbContext has no cached copy to prefer
            // over the database (BUG-078).
            return await _uow.ExecuteReadAsync<string>(async sp =>
            {
                // REQ-UOW-37: resolved from the lambda's own scope — never the constructor field.
                var artistRepository = sp.GetRequiredService<IArtistRepository>();
                var artist = await artistRepository.GetByIdAsync(idList[0], ct);
                return artist != null
                    ? $"Delete '{artist.Name}'?"
                    : "Delete artist?";
            }, ct);
        }
        return $"Delete {idList.Count} artists?";
    }

    /// <inheritdoc />
    public bool ShouldShowCharacterCounter(int currentLength) => currentLength > ShowCounterAt;

    /// <inheritdoc />
    public (string text, bool isWarning, bool isError) GetCharacterCounterInfo(int currentLength)
    {
        var text = $"{currentLength}/{MaxInputLength}";
        var isWarning = currentLength > 55;
        // Error only when ValidateNameInput would reject the same length (counter threshold
        // alignment, Form Validation Standard) — exactly MaxInputLength is still valid.
        var isError = currentLength > MaxInputLength;
        return (text, isWarning, isError);
    }
}
