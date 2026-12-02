---
id: shared-video-title-and-artist-read-from-youtube-and-a-stored-song-with-the-same-title-and-artist-is-opened
title: "Shared video: title and artist read from YouTube, and a stored song with the same title and artist is opened"
status: 🟡 In Progress
target: 2026-12-02
parent: music-sourcing-strategy
goal: A shared YouTube link prefills title and artist from the YouTube video itself, never from a catalog first hit, and opens the stored song when one has the same title and artist
kind: change
---

# Shared video: title and artist read from YouTube, and a stored song with the same title and artist is opened

A shared YouTube link prefills title and artist from the YouTube video itself, never from a catalog first hit, and opens the stored song when one has the same title and artist


## Origin

Helder, 2026-12-02, after the phone test: a shared "Thriller" video got the artist "Hexstatic" and, on a second run, "Don Drummond Jr.". The share prefill (REQ-MSRC-12) still searches MusicBrainz by title and takes the first hit. The 2026-11-28 iTunes change moved only the title suggestions off MusicBrainz. Helder's words: when the artist and the title are the same, open the stored song; artist and title must be inferred directly from YouTube, or the app will keep making the same mistake.

## Acceptance criteria

These amend REQ-MSRC-12 (`../2026-11-27-share-to-song-form-...`) and extend REQ-MSRC-19 (BUG-094).

| ID | Acceptance |
|----|------------|
| REQ-MSRC-25 | The title and the artist of a shared video come only from its YouTube oEmbed data (`title`, `author_name`). No catalog search (MusicBrainz, iTunes) chooses them. |
| REQ-MSRC-26 | Artist: when `author_name` ends with " - Topic", the artist is `author_name` without that suffix. Otherwise, when the cleaned title has the form "A - B", the artist is A. Otherwise the artist is left empty. |
| REQ-MSRC-27 | Title: the cleaned title (`KaraokeTitleRules.Clean`), without the leading "A - " part when REQ-MSRC-26 took A as the artist. |
| REQ-MSRC-28 | Examples: "Michael Jackson - Billie Jean (Official Video)" by "michaeljacksonVEVO" → title "Billie Jean", artist "Michael Jackson". "Thriller" by "Michael Jackson - Topic" → title "Thriller", artist "Michael Jackson". |
| REQ-MSRC-29 | No stored song holds the video, but one has the same title and the same artist (database collation, `CollationConstants.Default`) → the app opens that song's edit form with the link pending, as in REQ-MSRC-21/24. |
| REQ-MSRC-30 | MusicBrainz is used only after the prefill, to find the artist and release ids from the inferred title and artist. It is non-blocking and silent on failure, and it never changes the title or the artist. |

## Open points for Helder

- A title with no "A - B" form and an author that is not a " - Topic" channel (e.g. a karaoke channel) leaves the artist empty. Is that right, or should the author name be used?
- REQ-MSRC-30: keep the MBID lookup (it gives the cover image, BUG-099) or drop MusicBrainz from the share flow?
