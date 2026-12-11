---
id: feedback-when-a-shared-video-is-added-to-a-song
title: Feedback when a shared video is added to a song
status: 🟡 In Progress
target: 2026-12-02
parent: music-sourcing-strategy
goal: After a share adds a video to the song form, a short message says it was added and that Save is needed
kind: change
---

# Feedback when a shared video is added to a song

After a share adds a video to the song form, a short message says it was added and that Save is needed


## Idea to evaluate (Helder, 2026-12-02)

Besides the message, scroll the form automatically to the place where the shared video was added, so the user sees at once that it was added. If the URL list moves to a sheet or a page of its own (see `2026-12-02-find-more-youtube-videos-for-a-song-from-the-song-form`), open it and scroll to the new item. Adopt this only if it is a pattern that experts recommend and that is common in the industry; cite the sources.

## Acceptance criteria (2026-12-10, Claude's calls)

- **REQ-SVF-01** WHEN a share adds a video to the song form, the app SHALL show a short message saying the video was added and Save is needed.
- **REQ-SVF-02** WHEN the share adds nothing (for example the link is already listed), that message SHALL not show.

Automatic scrolling to the new row is not part of this: it still needs the expert-source check below.
