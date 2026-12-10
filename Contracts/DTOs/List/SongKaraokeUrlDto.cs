namespace MyVocaList.Contracts.DTOs.List;

public record SongKaraokeUrlDto(
    string VideoId,
    int SongId,
    int PlayCount,
    int? DurationSeconds,
    DateTime? LastUsedAt,
    DateTime AddedAt,
    string? Label,
    bool IsSuggested,
    string? Title = null,
    string? ThumbnailUrl = null)
{
    /// <summary>REQ-YTS-10: the video title, or "YouTube video" when none is known. Display text only, never stored.</summary>
    public string DisplayTitle => string.IsNullOrWhiteSpace(Title) ? "YouTube video" : Title;

    /// <summary>REQ-YTS-10: the known thumbnail address, or YouTube's standard one for the video.</summary>
    public string DisplayThumbnailUrl => string.IsNullOrWhiteSpace(ThumbnailUrl) ? DefaultThumbnailUrl(VideoId) : ThumbnailUrl;

    /// <summary>YouTube's standard thumbnail address of a video, available even when its details are not.</summary>
    public static string DefaultThumbnailUrl(string videoId) => $"https://i.ytimg.com/vi/{videoId}/hqdefault.jpg";
}
