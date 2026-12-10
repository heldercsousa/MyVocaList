using MyVocaList.Contracts.DTOs;

namespace MyVocaList.Domain.ServicesInterfaces;

/// <summary>Searches Wikidata for artists by name (REQ-WIKI-04).</summary>
public interface IWikidataArtistSearch
{
    /// <summary>Returns music acts only, in Wikidata's order. Throws on transport or JSON errors.</summary>
    Task<IReadOnlyList<WikidataArtist>> SearchMusicActsAsync(string name, CancellationToken ct = default);
}
