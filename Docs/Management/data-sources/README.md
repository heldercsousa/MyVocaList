# External data sources

The one place that says which provider serves what. Other live documents link here instead of naming providers.

| Need | Current source | Document |
|------|----------------|----------|
| Song title suggestions | iTunes Search API | [song-titles.md](song-titles.md) |
| Artist search, artist photo, song image | Wikidata, Wikimedia Commons | [artists.md](artists.md) |
| Lyrics | LRCLIB | [lyrics.md](lyrics.md) |
| Videos | YouTube | [videos.md](videos.md) |
| Venue address and picture | OpenStreetMap Nominatim, Wikidata, Commons | [venues.md](venues.md) |
| Crash reporting | Sentry | [crash-reporting.md](crash-reporting.md) |

How to refer to these documents and how to replace a source: [agent rule](../../../.claude/rules/path-data-sources.md).

## Dropped sources

| Source | Served | Replaced by |
|--------|--------|-------------|
| Deezer (2026-11-26) | Song and artist search, images. Its terms forbid local copies and mixing with video | [song titles](song-titles.md), [artists](artists.md) |
| MusicBrainz and Cover Art Archive (2026-12-10) | Catalog, identities, releases, covers. Unusable title search and frequent outages | [song titles](song-titles.md), [artists](artists.md) |
| YouTube Data API key (2026-11-26) | In-form video results. Helder will not use a key | [videos](videos.md) |

## Open across all sources

Before launch every song and video source needs a legal review, and no need may depend on a single source: [legal review item](../BusinessFeatures/music-sourcing-strategy/changes/2026-11-28-critical-song-data-sources-need-a-legal-review-and-alternatives-never-depend-on-one-source/README.md).
