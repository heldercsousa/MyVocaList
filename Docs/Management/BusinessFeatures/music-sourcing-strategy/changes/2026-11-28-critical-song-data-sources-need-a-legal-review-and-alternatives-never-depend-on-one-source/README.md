---
id: critical-song-data-sources-need-a-legal-review-and-alternatives-never-depend-on-one-source
title: "CRITICAL: song data sources need a legal review and alternatives - never depend on one source"
status: 💡 Pending
target: 2026-11-28
parent: music-sourcing-strategy
goal: Before launch, every song/video data source has a deep legal review and lasting-use guarantee; at least two viable sources with a replacement or rotation strategy
gate: Before launch (pre-MVP release)
kind: change
---

# CRITICAL: song data sources need a legal review and alternatives - never depend on one source

Before launch, every song/video data source has a deep legal review and lasting-use guarantee; at least two viable sources with a replacement or rotation strategy

## Context
Helder's direction, 2026-11-28:
- iTunes Search stays for now because it is already built.
- It cannot be relied on at launch, because its terms are a grey area (see `../../findings-song-search-alternatives-2026-11-28.md`). A ban after launch would cost MyVocaList its credibility with users.
- The app must never depend on one single source of information.

## Scope (Helder's requirements)
1. **Legal review of every candidate source.**
   - Each source gets a deep legal review, with a guarantee that the app can use it for as long as the source exists.
   - Preferred: sources that allow mirroring all or part of their data.
2. **At least two viable sources, more if possible.** Strategies to evaluate:
   - replacing one source with another;
   - falling back to another source when one fails;
   - spreading requests across sources in rotation (iTunes, MusicBrainz, and so on).
3. **Video platforms:** YouTube and every similar video service that presents itself as a YouTube alternative are candidates if they are legally viable.
4. **Survey depth:**
   - Every available alternative gets at least a surface check.
   - Any sign of viability gets a deep check.
5. **Ideas to evaluate (Helder):**
   - **YouTube local collection.** Collect YouTube data progressively within the quota (about 100 searches/day) and store it locally.
   - **MusicBrainz mirror.** Mirror the MusicBrainz data, which is downloadable, and host it behind a cloud API. Hosting costs are a known concern.
   - **Lyrics database.** Use LRCLIB, or another lyrics database, for search, provided it returns the essential song metadata.
   - **YouTube-first search.** List YouTube results automatically instead of depending on iTunes, Deezer, or MusicBrainz. Known MusicBrainz problems:
     - no automatic artist + title search;
     - frequent outages (HTTP 503).

## Facts checked on 2026-11-28 (to verify again during the review)
- **MusicBrainz** — https://musicbrainz.org/statistics and https://musicbrainz.org/doc/MusicBrainz_Database/Download
  - Size: 41,158,160 recordings and 3,054,899 artists.
  - Downloads: full PostgreSQL dumps are available. The core dump (`mbdump`) is CC0.
  - Restricted dumps: the derived, tag/genre and cover-art dumps are CC BY-NC-SA 3.0 (non-commercial).
  - Not stated: dump size and update cadence.
- **YouTube API Developer Policies** — https://developers.google.com/youtube/terms/developer-policies §III.E.4
  - API data may be stored for no longer than 30 calendar days, then it must be refreshed or deleted.
  - Consequence: a permanent, progressively built local copy conflicts with the 30-day rule.
  - Checked from a summary of part of the page; the full page still needs to be read.
- **LRCLIB** — https://lrclib.net/docs.md
  - Search: `GET /api/search?q=` searches title, artist and album as free text. It returns at most 20 rows, with title, artist, album and duration. No popularity field.
  - Access: no API key. Limits are about 45 requests/min, or about 90 with an identifying User-Agent.
  - Not found: terms of use, data licence, dump download.
  - Earlier test: "Don't Cry" did not return Guns N' Roses.

**Update 2026-12-12:** Deezer and MusicBrainz, named above, are no longer used. Review the sources listed in [data sources](../../../../data-sources/README.md).
