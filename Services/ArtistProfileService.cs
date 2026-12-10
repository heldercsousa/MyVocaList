using MyVocaList.Contracts.DTOs;
using MyVocaList.Domain.Constants;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.Exceptions;
using MyVocaList.Domain.Rules;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Domain.UnitOfWork;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MyVocaList.Services;

/// <summary>
/// Resolves artist photo + credit and description at runtime (REQ-MSRC-08, -09, -10):
/// MusicBrainz artist -> Wikidata relation -> P18 + description -> Commons image info. Nothing is persisted.
/// </summary>
public sealed partial class ArtistProfileService : IArtistProfileService
{
    private const string MusicBrainzBase = "https://musicbrainz.org/ws/2/";
    private const string WikidataApi = "https://www.wikidata.org/w/api.php";
    private const string CommonsApi = "https://commons.wikimedia.org/w/api.php";
    private const int ThumbnailWidth = 500;
    private static readonly string[] DescriptionLanguages = ["pt", "en"];
    private static readonly ArtistProfileDto EmptyProfile = new(null, null, null, null, null);

    private readonly HttpClient _httpClient;
    private readonly MusicBrainzRateLimiter _rateLimiter;
    // Governed dependency kept for the REQ-UOW-36/37 convention; never dereferenced - repositories come from the scope's `sp`.
    private readonly IArtistRepository _artistRepository;
    private readonly IUnitOfWork _uow;
    private readonly IImageStore _imageStore;
    private readonly ILogger<ArtistProfileService> _logger;
    private readonly IWikidataArtistSearch _search;

    public ArtistProfileService(
        HttpClient httpClient, MusicBrainzRateLimiter rateLimiter,
        IArtistRepository artistRepository, IUnitOfWork uow, IImageStore imageStore, ILogger<ArtistProfileService> logger,
        IWikidataArtistSearch search)
    {
        _search = search;
        _httpClient = httpClient;
        _rateLimiter = rateLimiter;
        _artistRepository = artistRepository;
        _uow = uow;
        _imageStore = imageStore;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ArtistProfileDto?> GetAsync(string mbid, CancellationToken ct = default)
    {
        if (!Guid.TryParse(mbid, out var id))
            return null;

        try
        {
            await _rateLimiter.WaitAsync(ct);
            using var mb = await GetJsonAsync($"{MusicBrainzBase}artist/{id:D}?inc=url-rels&fmt=json", ct);
            var qid = ReadWikidataId(mb.RootElement);

            return qid is null ? EmptyProfile : await ReadProfileAsync(qid, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException)
        {
            _logger.LogWarning(ex, "Artist profile lookup failed for {Mbid}", mbid);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<string?> AdoptPhotoIfMissingAsync(int artistId, ArtistProfileDto profile, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(profile.ImageUrl))
            return null;

        try
        {
            if (!await ArtistNeedsPictureAsync(artistId, ct))
                return null;   // REQ-MSRC-15: a picture the user set is never replaced

            await using var photo = new MemoryStream(await DownloadAsync(profile.ImageUrl, ct));
            var (imported, _, reference) = await _imageStore.ImportAsync(photo, ImageOwnerKind.Artist, ct);
            if (!imported || reference is null)
                return null;

            // Re-checked inside the write scope: a picture set while the download ran still wins.
            // BUG-102: a write body must return a success signal; a bare bool makes the unit of work throw and roll back.
            var (_, adopted) = await _uow.ExecuteAsync<(bool persist, string? imageReference)>(async sp =>
            {
                var repo = sp.GetRequiredService<IArtistRepository>();
                var artist = await repo.GetByIdAsync(artistId, ct);
                if (artist is null || !string.IsNullOrWhiteSpace(artist.ImageUrl))
                    return (false, null);
                artist.ImageUrl = ImageReferenceRules.Normalize(reference);
                artist.UpdatedAt = DateTime.UtcNow;
                await repo.UpdateAsync(artist, ct);
                return (artist.ImageUrl is not null, artist.ImageUrl);
            }, ct);
            return adopted;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException)
        {
            _logger.LogWarning(ex, "Artist photo adoption failed for artist {ArtistId}", artistId);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<ArtistProfileDto?> GetProfileAsync(string? wikidataId, string name, CancellationToken ct = default)
    {
        try
        {
            return await LookupProfileAsync(wikidataId, name, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (IsLookupFailure(ex))
        {
            _logger.LogWarning(ex, "Artist profile lookup failed for {ArtistName}", name);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<ArtistProfileDto?> GetProfileForArtistAsync(int artistId, CancellationToken ct = default)
    {
        try
        {
            var artist = await ReadArtistAsync(artistId, null, ct);
            if (artist is null)
                return EmptyProfile;

            var storedId = StoredWikidataId(artist);
            var name = artist.Name;
            var profile = await LookupProfileAsync(storedId, name, ct);
            if (storedId is null && profile.WikidataId is not null)
                await StoreLookupAsync(artistId, name, profile, null, ct);
            return profile;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (IsLookupFailure(ex))
        {
            _logger.LogWarning(ex, "Artist profile lookup failed for artist {ArtistId}", artistId);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<(bool success, string message, string? imageReference)> LookupAndAdoptAsync(int artistId, CancellationToken ct = default)
    {
        try
        {
            var artist = await ReadArtistAsync(artistId, null, ct);
            if (artist is null || !string.IsNullOrWhiteSpace(artist.ImageUrl) || artist.PhotoDeclined)
                return (true, "", null);

            // Captured before the HTTP calls, so a rename made while they run is detected in the write scope.
            var storedId = StoredWikidataId(artist);
            var name = artist.Name;
            var profile = await LookupProfileAsync(storedId, name, ct);
            if (profile.WikidataId is null)
                return (true, "", null);

            var (reference, failure) = await ImportPhotoAsync(artistId, profile.ImageUrl, ct);
            var adopted = await StoreLookupAsync(artistId, storedId is null ? name : null, profile, reference, ct);
            return failure is null ? (true, "", adopted) : (false, failure, null);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (IsLookupFailure(ex))
        {
            _logger.LogWarning(ex, "Artist photo lookup failed for artist {ArtistId}", artistId);
            return (false, "Could not look up the artist photo.", null);
        }
    }

    /// <inheritdoc />
    public async Task<ArtistPictureDto?> PreviewAsync(int? artistId, string? name, string? wikidataId, CancellationToken ct = default)
    {
        try
        {
            var artist = await ReadArtistAsync(artistId, name, ct);
            if (artist is not null && !string.IsNullOrWhiteSpace(artist.ImageUrl))
                return new ArtistPictureDto(artist.ImageUrl, artist.PhotoCredit, artist.PhotoLicenseUrl);
            if (artist?.PhotoDeclined == true)
                return null;

            var profile = await LookupProfileAsync(
                StoredWikidataId(artist) ?? wikidataId, string.IsNullOrWhiteSpace(name) ? artist?.Name : name, ct);
            if (profile.ImageUrl is null)
                return null;

            var owner = await _uow.ExecuteReadAsync<Artist?>(sp => sp.GetRequiredService<IArtistRepository>()
                .GetByExternalIdAsync(profile.WikidataId!, ProviderNames.Wikidata, ct), ct);
            return owner is not null && owner.Id != artist?.Id
                ? null
                : new ArtistPictureDto(profile.ImageUrl, profile.ImageCredit, profile.ImageLicenseUrl);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (IsLookupFailure(ex))
        {
            _logger.LogWarning(ex, "Artist photo preview failed for {ArtistName}", name);
            return null;
        }
    }

    // OperationCanceledException here is a timeout: caller cancellation is rethrown by an earlier clause.
    private static bool IsLookupFailure(Exception ex) =>
        ex is HttpRequestException or JsonException or IOException or ConstraintViolationException or OperationCanceledException;

    private static string? StoredWikidataId(Artist? artist) =>
        artist?.ExternalProvider == ProviderNames.Wikidata && !string.IsNullOrWhiteSpace(artist.ExternalId)
            ? artist.ExternalId
            : null;

    private Task<Artist?> ReadArtistAsync(int? artistId, string? name, CancellationToken ct) =>
        _uow.ExecuteReadAsync<Artist?>(async sp =>
        {
            var repo = sp.GetRequiredService<IArtistRepository>();
            var artist = artistId is { } id ? await repo.GetByIdAsync(id, ct) : null;
            return artist is null && !string.IsNullOrWhiteSpace(name) ? await repo.GetByNameAsync(name, ct) : artist;
        }, ct);

    /// <summary>Entry of the given ID, else of the automatic match on the name. No match gives an empty profile.</summary>
    private async Task<ArtistProfileDto> LookupProfileAsync(string? wikidataId, string? name, CancellationToken ct)
    {
        var qid = wikidataId is not null && QidRegex().IsMatch(wikidataId) ? wikidataId : null;
        if (qid is null && !string.IsNullOrWhiteSpace(name))
            qid = MusicActRules.AutomaticMatch(name, await _search.SearchMusicActsAsync(name, ct))?.Id;

        return qid is null ? EmptyProfile : await ReadProfileAsync(qid, ct);
    }

    private async Task<ArtistProfileDto> ReadProfileAsync(string qid, CancellationToken ct)
    {
        using var wd = await GetJsonAsync(
            $"{WikidataApi}?action=wbgetentities&ids={qid}&props=claims%7Cdescriptions&languages=pt%7Cen&format=json", ct);

        string? description = null, imageUrl = null, credit = null, licenseUrl = null;
        if (wd.RootElement.TryGetProperty("entities", out var entities) && entities.TryGetProperty(qid, out var entity))
        {
            description = ReadDescription(entity);
            var fileName = ReadP18(entity);
            if (fileName is not null)
                (imageUrl, credit, licenseUrl) = await ResolveCommonsImageAsync(fileName, ct);
        }

        return new ArtistProfileDto(imageUrl, credit, licenseUrl, description, qid);
    }

    /// <summary>Downloads and imports the photo. A failure is returned, not thrown, so that the ID is still stored.</summary>
    private async Task<(string? reference, string? failure)> ImportPhotoAsync(int artistId, string? url, CancellationToken ct)
    {
        if (url is null)
            return (null, null);

        try
        {
            await using var photo = new MemoryStream(await DownloadAsync(url, ct));
            var (imported, message, reference) = await _imageStore.ImportAsync(photo, ImageOwnerKind.Artist, ct);
            if (imported && reference is not null)
                return (reference, null);

            _logger.LogWarning("Artist photo import failed for artist {ArtistId}: {Reason}", artistId, message);
            return (null, string.IsNullOrWhiteSpace(message) ? "Could not save the artist photo." : message);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (IsLookupFailure(ex))
        {
            _logger.LogWarning(ex, "Artist photo download failed for artist {ArtistId}", artistId);
            return (null, "Could not download the artist photo.");
        }
    }

    /// <summary>
    /// One write scope that re-reads the artist (REQ-WIKI-08, -09). <paramref name="matchedName"/> is set when the ID came
    /// from the name match. Returns the adopted picture reference, or null when the picture was left as it was.
    /// </summary>
    private async Task<string?> StoreLookupAsync(
        int artistId, string? matchedName, ArtistProfileDto profile, string? reference, CancellationToken ct)
    {
        var wikidataId = profile.WikidataId!;
        var (_, adopted) = await _uow.ExecuteAsync<(bool persist, string? imageReference)>(async sp =>
        {
            var repo = sp.GetRequiredService<IArtistRepository>();
            var artist = await repo.GetByIdAsync(artistId, ct);
            if (artist is null
                || (matchedName is not null && !string.Equals(artist.Name, matchedName, StringComparison.OrdinalIgnoreCase)))
                return (false, null);

            var owner = await repo.GetByExternalIdAsync(wikidataId, ProviderNames.Wikidata, ct);
            if (owner is not null && owner.Id != artistId)
                return (false, null);

            var persist = false;
            if (string.IsNullOrWhiteSpace(artist.ExternalId) && string.IsNullOrWhiteSpace(artist.ExternalProvider))
            {
                artist.ExternalId = wikidataId;
                artist.ExternalProvider = ProviderNames.Wikidata;
                persist = true;
            }

            string? picture = null;
            if (reference is not null && string.IsNullOrWhiteSpace(artist.ImageUrl) && !artist.PhotoDeclined)
            {
                picture = artist.ImageUrl = ImageReferenceRules.Normalize(reference);
                artist.PhotoCredit = profile.ImageCredit;
                artist.PhotoLicenseUrl = profile.ImageLicenseUrl;
                persist = true;
            }

            if (persist)
            {
                artist.UpdatedAt = DateTime.UtcNow;
                await repo.UpdateAsync(artist, ct);
            }
            return (persist, picture);
        }, ct);
        return adopted;
    }

    private Task<bool> ArtistNeedsPictureAsync(int artistId, CancellationToken ct) =>
        _uow.ExecuteReadAsync<bool>(async sp =>
        {
            var artist = await sp.GetRequiredService<IArtistRepository>().GetByIdAsync(artistId, ct);
            return artist is not null && string.IsNullOrWhiteSpace(artist.ImageUrl);
        }, ct);

    private async Task<byte[]> DownloadAsync(string url, CancellationToken ct)
    {
        using var response = await _httpClient.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync(ct);
    }

    private async Task<(string? Url, string? Credit, string? LicenseUrl)> ResolveCommonsImageAsync(string fileName, CancellationToken ct)
    {
        var title = Uri.EscapeDataString("File:" + fileName);
        using var doc = await GetJsonAsync(
            $"{CommonsApi}?action=query&titles={title}&prop=imageinfo&iiprop=url%7Cextmetadata&iiurlwidth={ThumbnailWidth}&format=json", ct);

        if (!doc.RootElement.TryGetProperty("query", out var query) || !query.TryGetProperty("pages", out var pages))
            return default;
        foreach (var page in pages.EnumerateObject())
        {
            if (!page.Value.TryGetProperty("imageinfo", out var infos) || infos.GetArrayLength() == 0)
                continue;
            var info = infos[0];
            var meta = info.TryGetProperty("extmetadata", out var m) ? m : default;
            var license = MetaValue(meta, "LicenseShortName");
            if (string.IsNullOrWhiteSpace(license))
                return default;   // REQ-MSRC-08: no licence, no photo

            var url = Str(info, "thumburl") ?? Str(info, "url");
            if (url is null)
                return default;
            var author = StripHtml(MetaValue(meta, "Artist"));
            var credit = string.IsNullOrWhiteSpace(author) ? license : $"{author}, {license}";
            return (url, credit, MetaValue(meta, "LicenseUrl"));
        }
        return default;
    }

    private async Task<JsonDocument> GetJsonAsync(string url, CancellationToken ct)
    {
        using var response = await _httpClient.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();
        return await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
    }

    private static string? ReadWikidataId(JsonElement root)
    {
        if (!root.TryGetProperty("relations", out var rels) || rels.ValueKind != JsonValueKind.Array)
            return null;
        foreach (var rel in rels.EnumerateArray())
        {
            if (Str(rel, "type") != "wikidata" || !rel.TryGetProperty("url", out var url))
                continue;
            var resource = Str(url, "resource");
            var last = resource?[(resource.LastIndexOf('/') + 1)..];
            if (last is not null && QidRegex().IsMatch(last))
                return last;
        }
        return null;
    }

    private static string? ReadDescription(JsonElement entity)
    {
        if (!entity.TryGetProperty("descriptions", out var descriptions))
            return null;
        foreach (var lang in DescriptionLanguages)
            if (descriptions.TryGetProperty(lang, out var d) && Str(d, "value") is { Length: > 0 } value)
                return value;
        return null;
    }

    private static string? ReadP18(JsonElement entity)
    {
        if (!entity.TryGetProperty("claims", out var claims) || !claims.TryGetProperty("P18", out var p18)
            || p18.ValueKind != JsonValueKind.Array || p18.GetArrayLength() == 0)
            return null;
        var snak = p18[0];
        return snak.TryGetProperty("mainsnak", out var main) && main.TryGetProperty("datavalue", out var dv)
            ? Str(dv, "value")
            : null;
    }

    private static string? MetaValue(JsonElement meta, string key) =>
        meta.ValueKind == JsonValueKind.Object && meta.TryGetProperty(key, out var e) ? Str(e, "value") : null;

    private static string? Str(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()
            : null;

    private static string? StripHtml(string? html) =>
        html is null ? null : System.Net.WebUtility.HtmlDecode(HtmlTagRegex().Replace(html, string.Empty)).Trim();

    [GeneratedRegex("^Q[0-9]+$")]
    private static partial Regex QidRegex();

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex HtmlTagRegex();
}
