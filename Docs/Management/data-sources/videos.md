# Videos (YouTube)

Everything current about YouTube. No API key, from the developer or the user.

## How the app uses it

| Use | How | Spec |
|-----|-----|------|
| Find a video | YouTube's own search page inside the app; "Add to song" is an explicit tap. No result list built by the app, no filtering | [`REQ-YTS-*`](../BusinessFeatures/music-sourcing-strategy/changes/2026-12-02-find-more-youtube-videos-for-a-song-from-the-song-form/requirements.md) |
| Add a link | Shared to the app or pasted; the 11-character video id is stored against the song | [`REQ-MSRC-06`](../BusinessFeatures/music-sourcing-strategy/changes/2026-11-26-youtube-without-key-musicbrainz-catalog-wikidata-artist-images-replacing-deezer/README.md), [`REQ-MSRC-11`](../BusinessFeatures/music-sourcing-strategy/changes/2026-11-27-share-to-song-form-youtube-video-titles-and-thumbnails-artist-photo-adoption-and-song-image-fallback/README.md) |
| Play | Official IFrame player in a WebView, app id as Referer, no overlays, no audio extraction or background play | [`REQ-MSRC-07`](../BusinessFeatures/music-sourcing-strategy/changes/2026-11-26-youtube-without-key-musicbrainz-catalog-wikidata-artist-images-replacing-deezer/README.md) |
| Video rows | Title and thumbnail from the oEmbed endpoint, stored on the row; else YouTube's thumbnail and "YouTube video" | [`REQ-MSRC-14`](../BusinessFeatures/music-sourcing-strategy/changes/2026-11-27-share-to-song-form-youtube-video-titles-and-thumbnails-artist-photo-adoption-and-song-image-fallback/README.md), `REQ-YTS-10` |
| Prefill from a share | Title and artist from oEmbed `title` and `author_name` only; what they cannot give stays blank | [`REQ-MSRC-25` to `30`](../BusinessFeatures/music-sourcing-strategy/changes/2026-12-02-shared-video-title-and-artist-read-from-youtube-and-a-stored-song-with-the-same-title-and-artist-is-opened/README.md) |

**Code:** `Services/YouTubeOEmbedClient.cs`, `Services/YouTubeAddressService.cs`, `Services/YouTubePlayerHtmlBuilder.cs`, `Services/SharedVideoService.cs`, `Domain/Rules/YouTubeLinkRules.cs`, `Domain/Rules/YouTubeSearchLinkRules.cs`, `MyVocaList/UI/Pages/Songs/YouTubeSearchPage.xaml`, `YouTubePlayerPage.xaml`

## Terms and risks

Read on 2026-11-21 and 2026-11-22, some through summaries: [findings, sections 2 and 5](../BusinessFeatures/music-sourcing-strategy/findings.md). Sources: [Developer Policies](https://developers.google.com/youtube/terms/developer-policies), [Required Minimum Functionality](https://developers.google.com/youtube/terms/required-minimum-functionality).

- Scraping and undocumented APIs (InnerTube, YoutubeExplode-style libraries) are not allowed.
- Stored API data must be refreshed or deleted after 30 days. Whether a pasted id or oEmbed data counts as API data was not found.
- Open: `REQ-MSRC-07` says title and thumbnail are never stored, the later `REQ-MSRC-14` stores both. The app follows `REQ-MSRC-14`.
- Open: no clause was found that allows or forbids showing youtube.com in a WebView. To check in the legal review.
- With the Data API, the default quota is 100 searches a day for all users together; more needs a compliance audit.

## YouTube as a song-metadata source

Not decided. Today only a shared video's title and channel name are read.

From a web search on 2026-12-12, mostly secondary sources, nothing installed or tried:

- No official Google YouTube MCP server was found.
- Community servers wrap the official Data API (key and quota; video titles only) or use an unofficial YouTube Music API or scraping, which return artist, album and duration but are fragile ([yt-mcp](https://github.com/stevenmichiels/yt-mcp), [youtube-music-mcp](https://github.com/amarisaster/youtube-music-mcp)).
- The [Developer Policies](https://developers.google.com/youtube/terms/developer-policies) forbid scraping, as quoted by the search (page not opened).
- Inference: an MCP server serves AI tools. The phone app would still need the underlying API or a hosted service, under the same terms.
- Adding an MCP server to the development setup needs the [governance review](../../../.claude/library/mcp-governance.md).

## Related open items

- [Native results list](../BusinessFeatures/music-sourcing-strategy/changes/2026-12-09-native-youtube-results-list-api-key-route-or-other-keyless-possibilities/README.md)
