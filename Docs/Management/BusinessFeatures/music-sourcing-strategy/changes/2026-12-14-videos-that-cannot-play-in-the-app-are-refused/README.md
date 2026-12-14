---
id: videos-that-cannot-play-in-the-app-are-refused
title: Videos that cannot play in the app are refused
status: 💡 Pending
target: 2026-12-14
parent: music-sourcing-strategy
goal: A video that YouTube will not embed cannot be added to a song, so it is not discovered only when playing it
kind: change
---

# Videos that cannot play in the app are refused

A video that YouTube will not embed cannot be added to a song, so it is not discovered only when playing it


**Draft, awaiting the architect's approval. No code before approval.**

## Problem (phone test, 2026-12-13)

The "may not play inside the app" warning (REQ-YTS-05) is easy to miss, so the video is added and found to be unplayable only later. A shared video of this kind also gives an empty title and artist with no explanation.

## Proposed requirements

A video "cannot play in the app" when YouTube refuses its details (oEmbed HTTP 401).

| ID | Requirement |
|----|-------------|
| REQ-YTS-11 | While such a video is open in the inline search, "Add to song" is disabled and the bar says "This video won't play in the app. Choose another one." This replaces the warning-only behaviour of REQ-YTS-05. |
| REQ-YTS-12 | Sharing or pasting such a video adds no link and shows the same message. A share with no song form open does not open a New Song. |
| REQ-YTS-13 | When the check fails for any other reason (offline, timeout, another status), the video can be added as today. |
| REQ-YTS-14 | Links already saved on songs are kept. |

## Note

This reverses the decision of 2026-12-10 to warn and still allow adding.
