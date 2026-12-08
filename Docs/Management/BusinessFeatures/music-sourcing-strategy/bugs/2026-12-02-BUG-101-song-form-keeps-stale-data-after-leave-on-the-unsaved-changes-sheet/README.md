---
id: BUG-101
title: Song form keeps stale data after Leave on the unsaved-changes sheet
status: ✅ Done
severity: Major
target: 2026-12-02
parent: music-sourcing-strategy
goal: After Leave, the song form shows the target song or a clean form, never the data of the form that was left
closed: 2026-12
kind: bug
---

# Song form keeps stale data after Leave on the unsaved-changes sheet

After Leave, the song form shows the target song or a clean form, never the data of the form that was left


## Symptom
Reproduced on Helder's phone on 2026-12-02, over the USB cable, build `0.3.0-alpha.0.87` (see `Docs/DevEnv/device-debug-log.md`). Save was never tapped.

1. Open Edit Song for "Don't Cry".
2. Share the Billie Jean video from YouTube to the app.
3. The unsaved-changes sheet appears; tap **Leave**.

**Result:** the screen turns into "New Song" with an empty title, but it still shows the artist Guns N' Roses and the lyrics of Don't Cry. The YouTube URL list is empty, so the shared link was not applied either.

**Expected:** the form opened after Leave shows only the target (a clean New Song form with the shared link pending, or the stored song that matches the link).

## Not yet verified
- Likely cause, not confirmed: the `../songform` navigation carries no parameters and the form is not reset. The link stays queued in the inbox, because it is handed only to a form that is its target. Whether Shell reuses the same page instance is not known.
- The sheet appeared although nothing had been edited in this run; the form may already have been changed in an earlier run.

## Fix notes
- Severity Major (`bug-tracking.md`): two songs' data mixed in one form and the shared link lost. A failing regression test comes first (`SharedLinkInboxTests` or the song-form ViewModel tests).
- Touches the same files as the shared-video change (REQ-MSRC-25..30): do it after that change, or in the same worktree sequence, never in parallel.

## Fix (2026-12-04)
`ISharedLinkForm.ResetForm()` is called by the inbox after Leave and before the navigation; a form that stays open takes the pending link afterwards. Root cause still unconfirmed on the device (instance reuse suspected). See task-log.md.
