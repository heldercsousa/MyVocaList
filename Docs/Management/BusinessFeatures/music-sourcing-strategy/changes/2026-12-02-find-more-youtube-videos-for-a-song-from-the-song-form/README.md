---
id: find-more-youtube-videos-for-a-song-from-the-song-form
title: Find more YouTube videos for a song from the song form
status: 💡 Pending
target: 2026-12-02
parent: music-sourcing-strategy
goal: From the song form the user sees YouTube videos found for the song that are not yet linked to it, can play them, and adds one to the song's URL list only by an explicit action
kind: change
---

# Find more YouTube videos for a song from the song form

From the song form the user sees YouTube videos found for the song that are not yet linked to it, can play them, and adds one to the song's URL list only by an explicit action


## Helder's idea (2026-12-02) — not yet a spec

- Below the song's URL list, a second list "More videos" shows YouTube videos found automatically for the song. Nothing about them is stored locally. Videos already in the URL list are not shown there.
- They can be played from the form, as the linked videos can today.
- A video moves to the URL list, and leaves "More videos", only when the user asks for it in the UI.
- Alternative, as Spotify does: one list of live YouTube search results, with an icon or field on the right of each item marking the videos already linked to the song (loaded or being created). Order matters: the videos most important in the context first, then the ones not linked, with the ones just linked placed through the list.
- The search text sent to YouTube is shown in an editable field; editing it runs the search again.

## Priority (Helder, 2026-12-08)

Next work item. Searching inside the song form is far more valuable than sharing from YouTube, so the open share-flow points are parked (see `../../task-log.md` § Phone E2E results).

Input from that test: a video whose owner disabled embedding does not play in the app. The official search can filter these out (`search.list` with `type=video` and `videoEmbeddable=true`).

## Open points before a spec

- **Conflict with a shipped decision:** REQ-MSRC-04 (`2026-11-26-youtube-without-key-...`) removed the in-form results list together with the YouTube Data API key, which Helder will not use. Any in-form list needs a source of YouTube results that needs no key, and its terms of use must be checked (see `2026-11-28-critical-song-data-sources-need-a-legal-review-...`).
- **Small screens:** a list with its own search, mixed with the other form fields, may be wrong on a phone. Alternatives: an autocomplete with multiple selection, or a sheet or page of its own. Choose from patterns that experts recommend (MD3 and others), with sources.
