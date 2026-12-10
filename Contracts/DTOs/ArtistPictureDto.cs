namespace MyVocaList.Contracts.DTOs;

/// <summary>The picture to show for an artist before Save, with its credit when it is a Commons photo (REQ-WIKI-13, 14).</summary>
public record ArtistPictureDto(
    string ImageReference,
    string? Credit,
    string? LicenseUrl);
