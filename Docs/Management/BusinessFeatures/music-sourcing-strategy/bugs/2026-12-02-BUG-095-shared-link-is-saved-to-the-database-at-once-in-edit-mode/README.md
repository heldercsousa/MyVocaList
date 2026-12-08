---
id: BUG-095
title: Shared link is saved to the database at once in edit mode
status: ✅ Done
severity: Major
target: 2026-12-02
parent: music-sourcing-strategy
goal: In edit mode a shared link stays pending until Save, like in new mode, and Cancel discards it
closed: 2026-12
kind: bug
---

# Shared link is saved to the database at once in edit mode

In edit mode a shared link stays pending until Save, like in new mode, and Cancel discards it



## Root cause

In edit mode `SongFormViewModel.AddFromPasteAsync` calls `ISongKaraokeUrlService.AddUrlAsync` at once, so the shared link is in the database before Save.

## Acceptance criteria

Extends REQ-MSRC-11 ("unsaved until Save").

| ID | Acceptance |
|----|------------|
| REQ-MSRC-24 | In edit mode a shared or pasted link is added to the URL list as pending; nothing is written to the database until Save. Save stores it with the other changes. Cancel or Back without saving discards it, and the song keeps only its stored URLs. |
