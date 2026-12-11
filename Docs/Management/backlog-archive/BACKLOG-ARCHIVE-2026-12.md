# BACKLOG Archive — 2026-12

> Closed backlog rows completed in 2026-12, moved out of `Docs/Management/BACKLOG.md`. Rows use the slim PO template: Goal + one-sentence outcome + pointer. **Past BUG-NNN / feature lookups must grep all `backlog-archive/` files.**

## Business Features

<!-- BACKLOG:GENERATED:BEGIN archive-business -->
| Target | Feature/Item | Status | Notes |
|--------|--------------|--------|-------|
| 2026-11-27 | App crashes on navigation after a YouTube link is shared while the app is open (under: **Music sourcing strategy — Deezer / LRCLIB / YouTube / Bandokê / BYO Audio**) | ✅ Fixed | Goal: Sharing a link reuses the running app instance; navigating afterwards never crashes Pointer: `BusinessFeatures/music-sourcing-strategy/bugs/2026-11-27-BUG-093-app-crashes-on-navigation-after-a-youtube-link-is-shared-while-the-app-is-open/`. |
| 2026-12-02 | Shared YouTube link is attached to the open song form instead of the matching song, and saved without Save (under: **Music sourcing strategy — Deezer / LRCLIB / YouTube / Bandokê / BYO Audio**) | ✅ Done | Goal: A shared link always reaches the song that matches its title or URL (or a new song), never the form that happens to be open, and nothing is persisted before Save Pointer: `BusinessFeatures/music-sourcing-strategy/bugs/2026-12-02-BUG-094-shared-youtube-link-is-attached-to-the-open-song-form-instead-of-the-matching-song-and-saved-without-save/`. |
| 2026-12-02 | Shared link is saved to the database at once in edit mode (under: **Music sourcing strategy — Deezer / LRCLIB / YouTube / Bandokê / BYO Audio**) | ✅ Done | Goal: In edit mode a shared link stays pending until Save, like in new mode, and Cancel discards it Pointer: `BusinessFeatures/music-sourcing-strategy/bugs/2026-12-02-BUG-095-shared-link-is-saved-to-the-database-at-once-in-edit-mode/`. |
| 2026-12-02 | Song form keeps stale data after Leave on the unsaved-changes sheet (under: **Music sourcing strategy — Deezer / LRCLIB / YouTube / Bandokê / BYO Audio**) | ✅ Done | Goal: After Leave, the song form shows the target song or a clean form, never the data of the form that was left Pointer: `BusinessFeatures/music-sourcing-strategy/bugs/2026-12-02-BUG-101-song-form-keeps-stale-data-after-leave-on-the-unsaved-changes-sheet/`. |
| 2026-12-02 | Back from a share-opened song form goes to the Songs list (under: **Music sourcing strategy — Deezer / LRCLIB / YouTube / Bandokê / BYO Audio**) | 🔵 Superseded (closed 2026-12) | Goal: When the song form was opened by a share, Back, Save and Cancel return to the Songs list, not the page that was open before Pointer: `BusinessFeatures/music-sourcing-strategy/changes/2026-12-02-back-from-a-share-opened-song-form-goes-to-the-songs-list/`. |
| 2026-12-02 | Shared video: title and artist read from YouTube, and a stored song with the same title and artist is opened (under: **Music sourcing strategy — Deezer / LRCLIB / YouTube / Bandokê / BYO Audio**) | ✅ Done | Goal: A shared YouTube link prefills title and artist from the YouTube video itself, never from a catalog first hit, and opens the stored song when one has the same title and artist Pointer: `BusinessFeatures/music-sourcing-strategy/changes/2026-12-02-shared-video-title-and-artist-read-from-youtube-and-a-stored-song-with-the-same-title-and-artist-is-opened/`. |
| 2026-12-02 | Show the video version in the song's YouTube URL list (under: **Music sourcing strategy — Deezer / LRCLIB / YouTube / Bandokê / BYO Audio**) | ✅ Done | Goal: Each YouTube URL in the song form shows whether it is karaoke/acoustic, or the video's original title, so the right version can be picked Pointer: `BusinessFeatures/music-sourcing-strategy/changes/2026-12-02-show-the-video-version-in-the-song-s-youtube-url-list/`. |
| 2026-12-10 | Automatic artist photo is never saved (under: **Music sourcing strategy — Deezer / LRCLIB / YouTube / Bandokê / BYO Audio**) | ✅ Fixed | Goal: ArtistProfileService.AdoptPhotoIfMissingAsync passes a bare bool to UnitOfWork.ExecuteAsync, which has no success signal and throws, so the adopted photo is rolled back; found by code reading in plan review, not yet reproduced Pointer: `BusinessFeatures/music-sourcing-strategy/bugs/2026-12-10-BUG-102-automatic-artist-photo-is-never-saved/`. |
<!-- BACKLOG:GENERATED:END archive-business -->

## Dev Cycle Craft

<!-- BACKLOG:GENERATED:BEGIN archive-craft -->
| Target | Feature/Item | Status | Notes |
|--------|--------------|--------|-------|
| 2026-12-11 | Remove DevExpress leftovers and slim the guidelines (under: **UI library migration — DevExpress → Syncfusion, coexisting page by page**) | ✅ Done | Goal: no DevExpress left in code, config, hooks or guidelines; guidance points to official sources and real repo files. Pointer: `cross-cutting/ui-component-library-licensing/changes/2026-12-11-remove-devexpress-leftovers-and-slim-the-guidelines/`. |
<!-- BACKLOG:GENERATED:END archive-craft -->
