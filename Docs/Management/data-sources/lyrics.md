# Lyrics

**Source:** LRCLIB (https://lrclib.net/docs.md).

| | |
|---|---|
| Access | No key for reading. About 45 requests a minute anonymously, about 90 with a descriptive User-Agent; `Retry-After` must be honoured |
| Stored | Copied into the song on first open and shown in full on the song page |
| Spec | [Songs list, lyrics on first open](../BusinessFeatures/artists-songs/changes/2026-11-16-songs-list-searches-title-and-artist-deezer-versions-collapsed-deezer-artist-frozen-lyrics-on-first-open/requirements.md) |
| Code | `Services/LrclibLyricsProvider.cs`, `Services/SongLyricsService.cs` |

## Terms and risks (checked 2026-11-21)

- **LRCLIB grants no display licence**, and lyrics are copyrighted (Brazil: Lei 9.610/98).
- **Helder decides before release:** keep (risk accepted for a free app), show only on demand, or user-supplied lyrics only.
- No terms of use or data licence were found (2026-11-28).
- Evidence: [findings, section 3](../BusinessFeatures/music-sourcing-strategy/findings.md)
