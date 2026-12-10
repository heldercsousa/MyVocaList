namespace MyVocaList.Contracts.DTOs;

/// <summary>One result of a Wikidata name search; <paramref name="MatchedAlias"/> is set when the name matched an alias.</summary>
public record WikidataArtist(string Id, string Label, string? Description, string? MatchedAlias);
