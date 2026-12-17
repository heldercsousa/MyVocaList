---
id: shorter-image-helper-text-and-automatic-downscale-to-512x512
title: Shorter image helper text and automatic downscale to 512x512
status: ✅ Done
target: 2026-12-02
parent: artists-songs
goal: The image helper text is brief and only shown when there is no image; images larger than 512x512 are downscaled automatically instead of being refused
closed: 2026-12
kind: change
---

# Shorter image helper text and automatic downscale to 512x512

The image helper text is brief and only shown when there is no image; images larger than 512x512 are downscaled automatically instead of being refused

## Acceptance criteria (2026-12-10, Claude's calls)

- **REQ-IMGH-01** WHILE the picture field has no image, it SHALL show one short helper line; with an image it shows none.
- **REQ-IMGH-02** WHEN a picked image is larger than 512x512, the app SHALL downscale it to fit within 512x512, keeping the aspect ratio, instead of refusing it.
- **REQ-IMGH-03** Other checks on a picked file (type, unreadable file) stay.

Found at implementation: large pictures were never refused, they were centre-cropped. REQ-IMGH-02 replaces that crop for song and artist pictures (including downloaded artist photos); thumbnails and venue pictures are unchanged. This supersedes REQ-PIC-06, 07 and 16 of the 2026-11-13 pictures spec.
