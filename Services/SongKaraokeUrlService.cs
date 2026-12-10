using Microsoft.Extensions.DependencyInjection;
using MyVocaList.Contracts.DTOs;
using MyVocaList.Contracts.DTOs.List;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Domain.UnitOfWork;
using MyVocaList.Domain.Rules;

namespace MyVocaList.Services;

public class SongKaraokeUrlService : ISongKaraokeUrlService
{
    private readonly ISongKaraokeUrlRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IYouTubeOEmbedClient _oEmbed;
    private readonly ILogger<SongKaraokeUrlService> _logger;

    public SongKaraokeUrlService(ISongKaraokeUrlRepository repo, IUnitOfWork uow, IYouTubeOEmbedClient oEmbed, ILogger<SongKaraokeUrlService> logger)
    {
        _oEmbed = oEmbed;
        _repo = repo;
        _uow = uow;
        _logger = logger;
    }

    /// <inheritdoc />
    public string? ExtractVideoId(string rawUrl)
    {
        return YouTubeLinkRules.TryExtractVideoId(rawUrl, out var videoId) ? videoId : null;
    }

    /// <inheritdoc />
    public Task<List<SongKaraokeUrlDto>> GetUrlsForSongAsync(int songId, CancellationToken ct = default)
        => _uow.ExecuteReadAsync(async sp =>
        {
            // REQ-UOW-37: resolved from the lambda's own scope — never the constructor field.
            var repo = sp.GetRequiredService<ISongKaraokeUrlRepository>();
            var urls = await repo.GetBySongIdAsync(songId, ct);
            var suggested = urls.FirstOrDefault();
            return urls.Select((u, i) => ToDto(u, isSuggested: i == 0 && suggested != null)).ToList();
        }, ct);

    /// <inheritdoc />
    public Task<(bool success, string message, SongKaraokeUrlDto? url)> AddUrlAsync(
        int songId, string rawUrl, string? label = null, CancellationToken ct = default)
    {
        var videoId = ExtractVideoId(rawUrl);
        if (videoId is null)
            return Task.FromResult<(bool success, string message, SongKaraokeUrlDto? url)>(
                (false, "Not a valid YouTube URL.", null));

        return AddUrlCoreAsync(songId, videoId, label, ct);
    }

    private async Task<(bool success, string message, SongKaraokeUrlDto? url)> AddUrlCoreAsync(
        int songId, string videoId, string? label, CancellationToken ct)
    {
        // REQ-MSRC-14: the network call stays outside the transaction; a failure leaves the row without a title.
        // REQ-YTS-10: such a row still gets the standard thumbnail (Undo re-add included).
        var info = await _oEmbed.GetVideoInfoAsync(videoId, ct);

        return await _uow.ExecuteAsync<(bool success, string message, SongKaraokeUrlDto? url)>(async sp =>
        {
            // REQ-UOW-28: resolved from the lambda's own scope — never the constructor field.
            var repo = sp.GetRequiredService<ISongKaraokeUrlRepository>();

            if (await repo.ExistsAsync(songId, videoId, ct))
                return (false, "This URL is already saved for this song.", null);

            var entity = new SongKaraokeUrl
            {
                SongId = songId,
                VideoId = videoId,
                Label = label?.Trim() is { Length: > 0 } l ? l : null,
                AddedAt = DateTime.UtcNow,
                Title = info?.Title,
                ThumbnailUrl = info?.ThumbnailUrl ?? SongKaraokeUrlDto.DefaultThumbnailUrl(videoId)
            };

            await repo.AddAsync(entity, ct);
            // SaveChangesAsync deleted — the single save is owned by IUnitOfWork (REQ-UOW-10).
            return (true, string.Empty, ToDto(entity, isSuggested: false));
        }, ct);
    }

    /// <inheritdoc />
    public Task<YouTubeVideoInfo?> GetVideoInfoAsync(string videoId, CancellationToken ct = default)
        => _oEmbed.GetVideoInfoAsync(videoId, ct);

    /// <inheritdoc />
    public async Task<List<SongKaraokeUrlDto>> FillMissingVideoInfoAsync(int songId, CancellationToken ct = default)
    {
        var urls = await GetUrlsForSongAsync(songId, ct);
        var filled = new List<SongKaraokeUrlDto>();
        foreach (var url in urls.Where(u => string.IsNullOrWhiteSpace(u.Title)))
        {
            var info = await _oEmbed.GetVideoInfoAsync(url.VideoId, ct);
            if (info is null) continue;

            await _uow.ExecuteAsync(async sp =>
            {
                var repo = sp.GetRequiredService<ISongKaraokeUrlRepository>();
                await repo.UpdateVideoInfoAsync(songId, url.VideoId, info.Title, info.ThumbnailUrl, ct);
            }, ct);
            filled.Add(url with { Title = info.Title, ThumbnailUrl = info.ThumbnailUrl });
        }
        return filled;
    }

    /// <inheritdoc />
    public Task<(bool success, string message)> RemoveUrlAsync(
        int songId, string videoId, CancellationToken ct = default)
        => _uow.ExecuteAsync<(bool success, string message)>(async sp =>
        {
            // REQ-UOW-28: resolved from the lambda's own scope — never the constructor field.
            // REQ-UOW-33: RemoveAsync is ExecuteDeleteAsync-based; the explicit transaction opened
            // by IUnitOfWork.ExecuteAsync brings this bulk delete under the unit of work.
            var repo = sp.GetRequiredService<ISongKaraokeUrlRepository>();

            if (!await repo.ExistsAsync(songId, videoId, ct))
                return (false, "URL not found.");

            await repo.RemoveAsync(songId, videoId, ct);
            return (true, string.Empty);
        }, ct);

    /// <inheritdoc />
    public Task RecordPlayAsync(int songId, string videoId, CancellationToken ct = default)
        => _uow.ExecuteAsync(async sp =>
        {
            // REQ-UOW-28: resolved from the lambda's own scope — never the constructor field.
            // REQ-UOW-26: no-signal overload — always saves; RecordPlayAsync has no failure mode.
            // REQ-UOW-33: IncrementPlayCountAsync is ExecuteUpdateAsync-based; the explicit
            // transaction opened by IUnitOfWork.ExecuteAsync brings this bulk update under the unit of work.
            var repo = sp.GetRequiredService<ISongKaraokeUrlRepository>();
            await repo.IncrementPlayCountAsync(songId, videoId, ct);
        }, ct);

    /// <inheritdoc />
    public Task<SongKaraokeUrlDto?> GetSuggestedUrlAsync(int songId, CancellationToken ct = default)
        => _uow.ExecuteReadAsync(async sp =>
        {
            // REQ-UOW-37: resolved from the lambda's own scope — never the constructor field.
            var repo = sp.GetRequiredService<ISongKaraokeUrlRepository>();
            var entity = await repo.GetSuggestedAsync(songId, ct);
            return entity is null ? null : ToDto(entity, isSuggested: true);
        }, ct);

    private static SongKaraokeUrlDto ToDto(SongKaraokeUrl u, bool isSuggested)
        => new(u.VideoId, u.SongId, u.PlayCount, u.DurationSeconds, u.LastUsedAt, u.AddedAt, u.Label, isSuggested, u.Title, u.ThumbnailUrl);
}
