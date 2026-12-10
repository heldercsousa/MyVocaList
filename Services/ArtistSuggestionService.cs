using Microsoft.Extensions.DependencyInjection;
using MyVocaList.Contracts.DTOs;
using MyVocaList.Contracts.DTOs.Suggestions;
using MyVocaList.Domain.Constants;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.Resolution;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Domain.UnitOfWork;
using MyVocaList.Extensions.Strings;

namespace MyVocaList.Services;

/// <inheritdoc />
public class ArtistSuggestionService : IArtistSuggestionService
{
    private readonly IArtistRepository _artistRepository;
    private readonly IUnitOfWork _uow;
    private readonly IWikidataArtistSearch _wikidataSearch;
    private readonly ISimilarityScorer _scorer;
    private readonly INetworkStatus _networkStatus;
    private readonly ILogger<ArtistSuggestionService> _logger;

    public ArtistSuggestionService(
        IArtistRepository artistRepository,
        IUnitOfWork uow,
        IWikidataArtistSearch wikidataSearch,
        ISimilarityScorer scorer,
        INetworkStatus networkStatus,
        ILogger<ArtistSuggestionService> logger)
    {
        _artistRepository = artistRepository;
        _uow = uow;
        _wikidataSearch = wikidataSearch;
        _scorer = scorer;
        _networkStatus = networkStatus;
        _logger = logger;
    }

    /// <inheritdoc />
    // [AC] REQ-SFT-03/47: guard on the trimmed query OUTSIDE the lambda (no scope, no SQL below 2 chars);
    // the DB candidate pool is re-ranked in memory (ordering only, design § 6.4).
    public async Task<IReadOnlyList<ArtistSuggestionDto>> SearchNameLocalAsync(string query, CancellationToken ct = default)
    {
        var q = query.NormalizeSearchQuery();
        if (q.Length < SearchConstants.MinimumLocalQueryLength)
            return [];

        // REQ-UOW-37/38: repository resolved from the lambda's own scope, never the constructor field.
        var hits = await _uow.ExecuteReadAsync(async sp =>
        {
            var artistRepository = sp.GetRequiredService<IArtistRepository>();
            return await artistRepository.SearchNameCandidatesAsync(q, SimilarityConstants.PoolSize, ct);
        }, ct);

        // OrderByDescending is stable, so equal scores keep the DB (bm25) order. REQ-PIC-34: a local row carries
        // the stored artist picture reference (image URL or local reference); the UI resolves it for display.
        return hits
            .OrderByDescending(a => _scorer.RankScore(q, a.Name))
            .Take(SearchConstants.MaxSearchResults)
            .Select(a => new ArtistSuggestionDto(a.Id, a.Name, null, null, false, a.ImageUrl))
            .ToList();
    }

    /// <inheritdoc />
    // [AC] REQ-SFT-03/06/08/09/47/48/53, REQ-WIKI-04
    public async Task<ArtistRemoteSearchResult> SearchNameRemoteAsync(string query, CancellationToken ct = default)
    {
        var q = query.NormalizeSearchQuery();
        if (q.Length < SearchConstants.MinimumRemoteQueryLength)
            return new ArtistRemoteSearchResult([], RemoteSearchStatus.Ok);

        // Read live on every call, never cached (REQ-SFT-53).
        if (!_networkStatus.HasInternetAccess)
        {
            _logger.LogInformation("Remote artist search skipped: device has no internet access");
            return new ArtistRemoteSearchResult([], RemoteSearchStatus.Offline);
        }

        var acts = await TryFetchRemoteAsync(q, ct);
        if (acts is null)
            return new ArtistRemoteSearchResult([], RemoteSearchStatus.Unavailable);
        if (acts.Count == 0)
            return new ArtistRemoteSearchResult([], RemoteSearchStatus.Ok);

        // No HTTP inside the read scope: the fetch above has completed (REQ-UOW-43). The DB, not C#, decides
        // which remote names already exist locally (HARD RULE); the stored Wikidata ID catches renamed artists.
        var unknown = await _uow.ExecuteReadAsync(async sp =>
        {
            var artistRepository = sp.GetRequiredService<IArtistRepository>();
            var found = new List<WikidataArtist>();
            foreach (var act in acts)
            {
                var sameName = await artistRepository.GetByNamesCollatedAsync([act.Label], ct);
                if (sameName is { Count: > 0 })
                    continue;
                if (await artistRepository.GetByExternalIdAsync(act.Id, ProviderNames.Wikidata, ct) is null)
                    found.Add(act);
            }
            return found;
        }, ct);

        var remote = unknown
            .Take(SearchConstants.MaxSearchResults)
            .Select(a => new ArtistSuggestionDto(null, a.Label, a.Id, ProviderNames.Wikidata, true, Description: a.Description))
            .ToList();
        return new ArtistRemoteSearchResult(remote, RemoteSearchStatus.Ok);
    }

    // ── Helpers ──────────────────────────────────────────────────────────

    /// <summary>Returns null on any failure/timeout (Unavailable); rethrows caller cancellation.</summary>
    private async Task<IReadOnlyList<WikidataArtist>?> TryFetchRemoteAsync(string q, CancellationToken ct)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        linked.CancelAfter(SearchConstants.RemoteSearchTimeoutMilliseconds);
        try
        {
            return await _wikidataSearch.SearchMusicActsAsync(q, linked.Token);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Wikidata artist search failed or timed out for query '{Query}'", q);
            return null;
        }
    }
}
