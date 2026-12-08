---
id: BUG-094
title: Shared YouTube link is attached to the open song form instead of the matching song, and saved without Save
status: ✅ Done
severity: Critical
target: 2026-12-02
parent: music-sourcing-strategy
goal: A shared link always reaches the song that matches its title or URL (or a new song), never the form that happens to be open, and nothing is persisted before Save
closed: 2026-12
kind: bug
---

# Shared YouTube link is attached to the open song form instead of the matching song, and saved without Save

A shared link always reaches the song that matches its title or URL (or a new song), never the form that happens to be open, and nothing is persisted before Save


## Root cause

`SharedLinkInbox.Receive` hands the link to any song form that listens (`HasListener`), without checking which song that form holds. So a form open on song A takes a video that belongs to song B, or to no song.

## Decisions (Helder, 2026-12-02)

- The target song is matched by URL / video id only. Matching by title is a separate spec decision, not part of this fix.
- When the open form holds another song, or a new form already has user input, the app leaves it for the right song. If that form has unsaved changes, an `SfBottomSheet` asks first.
- BUG-095 is fixed in the same worktree, as a separate commit.

## Acceptance criteria

These extend REQ-MSRC-11 (share change `changes/2026-11-27-share-to-song-form-...`).

| ID | Acceptance |
|----|------------|
| REQ-MSRC-19 | A share always resolves its target by video id: the stored song that holds that video, else a new song. This holds whatever page or form is open. |
| REQ-MSRC-20 | The link is handed to the open song form only when that form is the target: an edit form of the matching song, or an add form with no user input when no stored song holds the video. |
| REQ-MSRC-21 | Otherwise the app navigates to the target: the matching song's edit form, or a new add form with the link pending. The song that was open gets no link. |
| REQ-MSRC-22 | If the form being left has unsaved changes, an `SfBottomSheet` asks before leaving. Keep editing: the app stays and the link is dropped. Leave: the changes are discarded and the app navigates as in REQ-MSRC-21. |
| REQ-MSRC-23 | A share received while a page other than a song form is open (e.g. About) navigates exactly as from the Songs list. |
