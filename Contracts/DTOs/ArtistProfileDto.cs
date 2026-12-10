namespace MyVocaList.Contracts.DTOs;

/// <summary>Runtime artist profile (REQ-MSRC-08, -09). Never persisted.</summary>
public record ArtistProfileDto(
    string? ImageUrl,
    string? ImageCredit,
    string? ImageLicenseUrl,
    string? Description);
