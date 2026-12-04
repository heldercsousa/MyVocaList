using MyVocaList.Contracts.DTOs;
using MyVocaList.Contracts.DTOs.Suggestions;
using MyVocaList.Domain.Constants;
using MyVocaList.Domain.Rules;
using Microsoft.Extensions.DependencyInjection;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Domain.UnitOfWork;

namespace MyVocaList.Services;

/// <inheritdoc />
public sealed class SharedVideoService : ISharedVideoService
{
    private const string Separator = " - ";

    private readonly IYouTubeOEmbedClient _oEmbed;
    // Governed dependency kept for the REQ-UOW-36/37 convention; never dereferenced - the repository comes from the scope's `sp`.
    private readonly ISongKaraokeUrlRepository _urlRepository;
    private readonly IUnitOfWork _uow;
    private readonly ILogger<SharedVideoService> _logger;

    public SharedVideoService(
        IYouTubeOEmbedClient oEmbed,
        ISongKaraokeUrlRepository urlRepository, IUnitOfWork uow, ILogger<SharedVideoService> logger)
    {
        _oEmbed = oEmbed;
        _urlRepository = urlRepository;
        _uow = uow;
        _logger = logger;
    }

    /// <inheritdoc />
    // [AC] REQ-MSRC-11
    public async Task<SharedVideoTarget?> ResolveTargetAsync(string sharedText, CancellationToken ct = default)
    {
        if (!YouTubeLinkRules.TryExtractVideoId(sharedText, out var videoId))
            return null;

        try
        {
            // REQ-UOW-37: the repository comes from the lambda's own scope.
            var songId = await _uow.ExecuteReadAsync(
                sp => sp.GetRequiredService<ISongKaraokeUrlRepository>().FindSongIdByVideoIdAsync(videoId, ct), ct);
            return songId is null
                ? await FindSongWithSameTitleAndArtistAsync(videoId, ct)
                : new SharedVideoTarget(videoId, songId);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            // The lookup failing must not lose the link: the form still opens, in add mode.
            _logger.LogWarning(ex, "Looking up the song of shared video {VideoId} failed", videoId);
            return new SharedVideoTarget(videoId, null);
        }
    }

    /// <summary>REQ-MSRC-29: no song holds the video; a stored song with the same title and artist (database collation) is edited, link pending.</summary>
    private async Task<SharedVideoTarget> FindSongWithSameTitleAndArtistAsync(string videoId, CancellationToken ct)
    {
        var info = await _oEmbed.GetVideoInfoAsync(videoId, ct);
        if (info is null)
            return new SharedVideoTarget(videoId, null);

        var (title, artist) = ParseTitleAndArtist(info);
        if (artist is null || title.Length == 0)
            return new SharedVideoTarget(videoId, null);

        var hits = await _uow.ExecuteReadAsync(
            sp => sp.GetRequiredService<ISongRepository>().FindByTitleAndArtistNamesAsync([(title, artist)], ct), ct);
        return hits.Count > 0
            ? new SharedVideoTarget(videoId, hits[0].SongId, LinkAttached: false)
            : new SharedVideoTarget(videoId, null);
    }

    /// <inheritdoc />
    // [AC] REQ-MSRC-25..28, REQ-MSRC-30
    public async Task<VideoPrefill?> PrefillAsync(string videoId, CancellationToken ct = default)
    {
        var info = await _oEmbed.GetVideoInfoAsync(videoId, ct);
        if (info is null)
            return null;

        var (title, artist) = ParseTitleAndArtist(info);
        var match = artist is null
            ? null
            : new SongSuggestionDto(LocalId: null, Title: title, ArtistName: artist, LocalArtistId: null,
                ExternalId: null, ExternalProvider: null, IsRemote: false);
        return new VideoPrefill(title, match);
    }

    /// <summary>REQ-MSRC-26..28: artist from a " - Topic" channel, else from an "A - B" title, else null; never the channel name.</summary>
    private static (string title, string? artist) ParseTitleAndArtist(YouTubeVideoInfo info)
    {
        var cleaned = KaraokeTitleRules.Clean(info.Title, info.AuthorName);

        const string topic = " - Topic";
        var channel = info.AuthorName?.Trim();
        if (channel is not null && channel.EndsWith(topic, StringComparison.OrdinalIgnoreCase) && channel.Length > topic.Length)
            return (cleaned, channel[..^topic.Length].Trim());

        var parts = cleaned.Split(Separator, 2, StringSplitOptions.TrimEntries);
        return parts.Length == 2 && parts[0].Length > 0 && parts[1].Length > 0 ? (parts[1], parts[0]) : (cleaned, null);
    }
}
