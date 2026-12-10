using MyVocaList.Contracts.DTOs;
using MyVocaList.Domain.Rules;
using MyVocaList.Domain.ServicesInterfaces;
using System.Text.Json;

namespace MyVocaList.Services;

/// <summary>Wikidata <c>wbsearchentities</c> name search: English first, Portuguese when English has no music act.</summary>
public sealed class WikidataArtistSearch : IWikidataArtistSearch
{
    private const string WikidataApi = "https://www.wikidata.org/w/api.php";
    private const int ResultLimit = 10;

    private readonly HttpClient _httpClient;

    public WikidataArtistSearch(HttpClient httpClient) => _httpClient = httpClient;

    /// <inheritdoc />
    public async Task<IReadOnlyList<WikidataArtist>> SearchMusicActsAsync(string name, CancellationToken ct = default)
    {
        var english = await SearchAsync(name, "en", ct);
        return english.Count > 0 ? english : await SearchAsync(name, "pt", ct);
    }

    private async Task<IReadOnlyList<WikidataArtist>> SearchAsync(string name, string language, CancellationToken ct)
    {
        // uselang=en keeps the descriptions English, which the music act rule reads.
        var url = $"{WikidataApi}?action=wbsearchentities&type=item&format=json&language={language}&uselang=en" +
                  $"&limit={ResultLimit}&search={Uri.EscapeDataString(name)}";

        using var response = await _httpClient.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        // The API reports its own errors with HTTP 200 and no "search" array.
        if (!json.RootElement.TryGetProperty("search", out var search) || search.ValueKind != JsonValueKind.Array)
            throw new JsonException("Wikidata search response has no result list");

        var acts = new List<WikidataArtist>();
        foreach (var item in search.EnumerateArray())
        {
            var id = ReadString(item, "id");
            var label = ReadString(item, "label");
            var description = ReadString(item, "description");
            if (id is null || label is null || !MusicActRules.IsMusicAct(description))
                continue;

            var alias = item.TryGetProperty("match", out var match) && ReadString(match, "type") == "alias"
                ? ReadString(match, "text")
                : null;
            acts.Add(new WikidataArtist(id, label, description, alias));
        }

        return acts;
    }

    private static string? ReadString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
