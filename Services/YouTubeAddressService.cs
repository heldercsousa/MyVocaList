using MyVocaList.Domain.Rules;
using MyVocaList.Domain.ServicesInterfaces;

namespace MyVocaList.Services;

/// <inheritdoc />
public sealed class YouTubeAddressService : IYouTubeAddressService
{
    /// <inheritdoc />
    public YouTubeAddressEvaluation Evaluate(string? address, IReadOnlyCollection<string> addedVideoIds)
    {
        // YouTubeLinkRules also finds links inside shared text, so require the whole input to be one web address:
        // an intent: or vnd.youtube: link must never yield an id (it can carry the previous video's).
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || !YouTubeLinkRules.TryExtractVideoId(uri.AbsoluteUri, out var videoId))
        {
            return new(YouTubeAddressStatus.NoVideo, null);
        }

        var status = addedVideoIds.Contains(videoId, StringComparer.Ordinal)
            ? YouTubeAddressStatus.AlreadyAdded
            : YouTubeAddressStatus.CanAdd;

        return new(status, videoId);
    }
}
