namespace MyVocaList.Contracts.DTOs;

/// <summary>Runtime artist profile (REQ-WIKI-06). <c>WikidataId</c> is the entry that was used, null when none matched.</summary>
public record ArtistProfileDto(
    string? ImageUrl,
    string? ImageCredit,
    string? ImageLicenseUrl,
    string? Description,
    string? WikidataId);
