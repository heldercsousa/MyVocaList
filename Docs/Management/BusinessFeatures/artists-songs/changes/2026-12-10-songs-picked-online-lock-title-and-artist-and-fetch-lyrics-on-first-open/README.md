---
id: songs-picked-online-lock-title-and-artist-and-fetch-lyrics-on-first-open
title: Songs picked online lock title and artist and fetch lyrics on first open
status: 💡 Pending
target: 2026-12-10
parent: artists-songs
goal: Decide and apply whether songs picked from Apple Music, which store no online ID, keep title and artist locked and get one lyrics lookup on first open, as decided earlier for online songs
kind: change
---

# Songs picked online lock title and artist and fetch lyrics on first open

Decide and apply whether songs picked from Apple Music, which store no online ID, keep title and artist locked and get one lyrics lookup on first open, as decided earlier for online songs


## Context (2026-12-10)

Apple Music picks store no external identity, so these rules apply to no new pick, and to no song at all once MusicBrainz identities are cleared:

- Title and artist locked: REQ-SLD-12 to 15, 30, 36 to 38.
- Lyrics lookup on first open: REQ-SLD-19.
- External-identity duplicate guard: REQ-SFT-26, 39.

Split from `drop-musicbrainz-and-use-one-consistent-song-image-source` with Helder's approval. The decision is still Helder's.

**Update 2026-12-12:** current sources: [song titles](../../../../data-sources/song-titles.md), [lyrics](../../../../data-sources/lyrics.md).
