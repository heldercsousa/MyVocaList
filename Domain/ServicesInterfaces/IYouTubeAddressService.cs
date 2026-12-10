namespace MyVocaList.Domain.ServicesInterfaces;

/// <summary>What the "Find videos" page can offer for the address it is showing (REQ-YTS-04).</summary>
public enum YouTubeAddressStatus
{
    NoVideo,
    CanAdd,
    AlreadyAdded,
}

/// <summary>Result of evaluating one page address; <paramref name="VideoId"/> is null only for <see cref="YouTubeAddressStatus.NoVideo"/>.</summary>
public sealed record YouTubeAddressEvaluation(YouTubeAddressStatus Status, string? VideoId);

public interface IYouTubeAddressService
{
    /// <summary>
    /// Evaluates a web page address against the video ids already linked or pending.
    /// Synchronous and stateless: the result always belongs to <paramref name="address"/>.
    /// </summary>
    YouTubeAddressEvaluation Evaluate(string? address, IReadOnlyCollection<string> addedVideoIds);
}
