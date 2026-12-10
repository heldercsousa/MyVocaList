using MyVocaList.Contracts.DTOs;

namespace MyVocaList.Domain.ServicesInterfaces;

/// <summary>Resolves an artist's photo + credit and description at runtime (REQ-MSRC-08, -09, -10).</summary>
public interface IArtistProfileService
{
    /// <summary>Returns the profile for a MusicBrainz artist id, or null when the lookup fails or the id is invalid.</summary>
    Task<ArtistProfileDto?> GetAsync(string mbid, CancellationToken ct = default);

    /// <summary>
    /// Stores the profile photo as the artist's own picture when the artist has none (REQ-MSRC-15). A stored picture is
    /// never replaced. Returns the new image reference, or null when nothing was adopted (picture exists, no photo, failure).
    /// </summary>
    Task<string?> AdoptPhotoIfMissingAsync(int artistId, ArtistProfileDto profile, CancellationToken ct = default);

    /// <summary>
    /// Looks up the profile by Wikidata id, else by the automatic match of <paramref name="name"/>. Writes nothing.
    /// Returns null when the lookup fails and an all-null profile when nothing matches.
    /// </summary>
    Task<ArtistProfileDto?> GetProfileAsync(string? wikidataId, string name, CancellationToken ct = default);

    /// <summary>
    /// The profile of a stored artist (artist page description). An id found by the automatic match is stored on the
    /// artist unless another artist already uses it (REQ-WIKI-09). Returns null when the lookup fails.
    /// </summary>
    Task<ArtistProfileDto?> GetProfileForArtistAsync(int artistId, CancellationToken ct = default);

    /// <summary>
    /// Looks up and stores the Commons photo of an artist with no picture and no declined photo (REQ-WIKI-07 to 10).
    /// Success with a null reference means there was nothing to adopt.
    /// </summary>
    Task<(bool success, string message, string? imageReference)> LookupAndAdoptAsync(int artistId, CancellationToken ct = default);

    /// <summary>The picture to show before Save (REQ-WIKI-13). Writes nothing; null when there is none to show.</summary>
    Task<ArtistPictureDto?> PreviewAsync(int? artistId, string? name, string? wikidataId, CancellationToken ct = default);
}
