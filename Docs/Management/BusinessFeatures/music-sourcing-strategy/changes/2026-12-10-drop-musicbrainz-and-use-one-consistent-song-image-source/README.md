---
id: drop-musicbrainz-and-use-one-consistent-song-image-source
title: Drop MusicBrainz and use one consistent song image source
status: 🟡 In Progress
target: 2026-12-10
parent: music-sourcing-strategy
goal: MusicBrainz is no longer used anywhere; the song image is the same while picking, after saving and in lists, from a source whose terms allow it (Wikimedia Commons chosen)
kind: change
---

# Drop MusicBrainz and use one consistent song image source

MusicBrainz is no longer used anywhere; the song image is the same while picking, after saving and in lists, from a source whose terms allow it (Wikimedia Commons chosen)

## Helder's decision (2026-12-10)

- Abandon MusicBrainz entirely.
- One reliable image source, used in all situations.
- Prefer the album cover of the autocomplete pick, only if allowed and legal; otherwise the artist picture.
- Free options only; no paying for now. This drops Music Story and paid TheAudioDB (see `findings.md`).

## What the terms say (read 2026-12-10; not a legal opinion)

| Source | Finding |
|---|---|
| iTunes album art | Allowed "only to promote store content and not for entertainment purposes", beside a store badge. Our use is not that. [Apple](https://performance-partners.apple.com/search-api) |
| Deezer artist picture | [Developer terms](https://developers.deezer.com/termsofuse): non-commercial use only without a written agreement; no "local copy of any Content"; "shall not combine any Content with visual or audiovisual images"; the [logo page](https://developers.deezer.com/guidelines/logo) requires a visible Deezer logo. No sentence permits storing or showing artist pictures. Whether a stored URL counts as a copy is not stated. |

**Decided (2026-12-10):** Wikimedia Commons artist photo or a placeholder; Wikidata name search for online artist suggestions. Spec: `requirements.md` and `design.md`, awaiting Helder's approval.
