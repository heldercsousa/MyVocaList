---
id: shared-video-title-and-artist-in-either-order-without-title-noise
title: "Shared video: title and artist in either order, without title noise"
status: 💡 Pending
target: 2026-12-14
parent: music-sourcing-strategy
goal: A shared karaoke video fills title and artist correctly whichever comes first, and leftover emoji or channel wording no longer stops the stored song from opening
kind: change
---

# Shared video: title and artist in either order, without title noise

A shared karaoke video fills title and artist correctly whichever comes first, and leftover emoji or channel wording no longer stops the stored song from opening


**Draft, awaiting the architect's approval. No code before approval.**

## Problem (phone test, 2026-12-13)

- "Beat It - Michael Jackson Karaoke 【No Guide Melody】 Instrumental" gave title "Michael Jackson 【No Guide Melody】" and artist "Beat It". REQ-MSRC-26 always reads "A - B" as artist then title, and many karaoke channels write title then artist.
- "Metallica – Enter Sandman 🎤 Karaoke ⚡Rock 90's" kept "🎤 ⚡Rock 90's" in the title, so the stored song was not opened (REQ-MSRC-29).

## Proposed requirements

| ID | Requirement |
|----|-------------|
| REQ-MSRC-31 | When the cleaned title has the form "A - B" and B, but not A, is the name of a stored artist (compared with the database collation), the artist is B and the title is A. In every other case REQ-MSRC-26 and REQ-MSRC-27 apply. A " - Topic" channel still decides the artist. |
| REQ-MSRC-32 | Cleaning drops everything from the first emoji or pictograph to the end of the title, and drops text inside 【 】. If this would leave the title empty, only the emoji and pictograph characters are removed. |

## Open question

When neither side is a stored artist, a "Title - Artist" video is still read the wrong way round. Proposal: accept this and let the user correct the form. The alternative is to ask an online artist source, which REQ-MSRC-25 and REQ-MSRC-30 rule out today.
