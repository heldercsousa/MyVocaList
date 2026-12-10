namespace MyVocaList.Contracts.DTOs.Suggestions;

/// <summary>
/// A single artist autocomplete row. <see cref="LocalId"/> non-null means a local DB record;
/// <see cref="IsRemote"/> true means the row came from the Wikidata name search.
/// </summary>
/// <param name="LocalId">Local Artist id; non-null => local record.</param>
/// <param name="Name">Display/artist name.</param>
/// <param name="ExternalId">External provider id (remote rows; also local rows that carry one).</param>
/// <param name="ExternalProvider">Provider name (e.g. "Wikidata").</param>
/// <param name="IsRemote">True when sourced from the remote search.</param>
/// <param name="ImageUrl">
/// The stored artist image reference (image URL or local reference) of a local row (REQ-PIC-34); null when
/// none and for remote rows.
/// </param>
/// <param name="Description">Wikidata description of a remote row (REQ-WIKI-04); null for local rows.</param>
public sealed record ArtistSuggestionDto(
    int? LocalId,
    string Name,
    string? ExternalId,
    string? ExternalProvider,
    bool IsRemote,
    string? ImageUrl = null,
    string? Description = null);
