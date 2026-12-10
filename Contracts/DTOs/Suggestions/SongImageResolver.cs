namespace MyVocaList.Contracts.DTOs.Suggestions;

/// <summary>
/// Pure picture priority for a song: its own picture, the artist picture, then the placeholder (REQ-WIKI-11).
/// </summary>
public static class SongImageResolver
{
    /// <summary>The first available image reference: song, then artist; null shows the placeholder.</summary>
    public static string? Resolve(string? songImage, string? artistImage) => songImage ?? artistImage;
}
