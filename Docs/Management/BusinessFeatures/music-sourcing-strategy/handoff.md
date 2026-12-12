# Session Handoff — Music sourcing strategy (share flow) — 2026-12-02

> **Update 2026-12-12:** MusicBrainz was dropped on 2026-12-10, so the MusicBrainz questions below are settled. Current sources: [data sources](../../data-sources/README.md).

The previous session (2026-11-25 → 2026-12-02) was closed by Helder for efficiency. Its full transcript, for any detail not here: `C:\Users\helde\.claude\projects\C--Users-helde-source-repos-MyVocaList\e75a0df1-3087-448c-90ea-221641ce43fa.jsonl` (search it, never read it whole).

## Standing preferences (from Helder, this session)
- Report to Helder in Portuguese.
- Cheap subagents, short briefs — Helder is short on tokens.
- Never assert anything without being sure; say what was not verified.
- Deploy only when asked. Uninstalling the app deletes its data: ask first. Never tap Save on the phone.
- The phone (Samsung S23 Ultra) can be connected by USB (`adb -d`); "always trust this device" is on. Helder prefers that Claude drives the app on the phone itself instead of asking him to follow manual steps. Log device sessions in `Docs/DevEnv/device-debug-log.md`.
- All phone tests of this session ran with the phone connected **by USB cable to Helder's Acer notebook** (cable bought and first used 2026-11-28). The stale form after Leave and Thriller's wrong artist / no image were reproduced that way on 2026-12-02, with Claude driving the app over adb (details in `device-debug-log.md`).

## Current state
- develop is clean at `f5e0800f`. Last full test run (BUG-094/095): 2229 passed, 0 failed; Android build 0 errors.
- BUG-094 + BUG-095 are merged into develop and are **To Review** (task-log entry in `task-log.md`). Their phone E2E is not done: tests **1** and **2b** remain (the leave sheet on screen, the `../` route, the share from About).

## Stream 1 — Shared video: title and artist from YouTube (🟡, awaiting Helder's approval)
Spec change: `changes/2026-12-02-shared-video-title-and-artist-read-from-youtube-and-a-stored-song-with-the-same-title-and-artist-is-opened/README.md` (REQ-MSRC-25..30).

Root cause found: `SharedVideoService.PrefillAsync` (`Services/SharedVideoService.cs` ~line 63) cleans the oEmbed title with `KaraokeTitleRules.Clean`, then searches MusicBrainz recordings by title and takes the first hit (~lines 108-109), which picks the wrong artist. REQ-MSRC-12 was never updated when the iTunes change (2026-11-28, REQ-ITS-01..18; REQ-ITS-11: MusicBrainz only after the pick, for MBIDs) moved the title suggestions to iTunes. `ToSuggestion` passes no `ReleaseMbid`, so no cover image (likely BUG-099).

Helder's decisions (2026-12-02): when artist and title match a stored song, open that song in edit mode; artist and title must be inferred directly from YouTube ("ou o app tenderá a cometer o mesmo erro").

**Question pending to Helder** — approve REQ-MSRC-25..30 as written, or adjust:
1. Title not "A - B" and channel not " - Topic" (e.g. a karaoke channel): artist left **empty** (alternative: use the channel name).
2. **Keep** the MusicBrainz MBID lookup after the prefill (source of the cover image, BUG-099), or drop MusicBrainz from the share flow.

After approval: one implementor subagent in a worktree on a task branch. Red tests first for REQ-MSRC-25..30 (parsing rules incl. the two REQ-MSRC-28 examples, the title+artist match using `CollationConstants.Default`, no catalog choosing title/artist) in `SharedVideoServiceTests` and `SharedLinkInboxTests`; then the fix in `SharedVideoService.PrefillAsync` and `SharedLinkInbox.RouteAsync`. Then phone E2E with the two real videos (Billie Jean, Thriller `Z85lxckrtzg`) plus BUG-094/095 tests 1 and 2b.

## Proposals not yet answered by Helder
- BUG-099 (no image on a shared song) may be fixed by REQ-MSRC-30 — check after Stream 1 before fixing it separately.
- BUG-094/095 open points (in `task-log.md` § Open points for Helder): image changes do not mark the form dirty; removing a stored URL in edit mode is immediate; pending links saved in edit mode get no oEmbed title/thumbnail (related to BUG-097); unused `ct` in `AddFromPasteAsync`; one flaky test `SongFormViewModelFrozenArtistTests.EditMode_LocalOnlySongAfterLoad_ArtistBecomesEditableAndNotifies`.

## Other open work (independent of Stream 1 unless noted)
- **BUG-101** (Major, 💡): song form keeps stale data after Leave — registered 2026-12-02 on Helder's go-ahead; symptom and repro in `bugs/2026-12-02-BUG-101-…/README.md`. Same files as Stream 1: do it **after** Stream 1, failing test first.
- Minor bugs BUG-097, BUG-098, BUG-100 — table in `task-log.md` § Minor bugs. BUG-097 and BUG-100 touch the song form / share flow: do them **after** Stream 1. BUG-098 (similar-artist sheet on an identical name) is independent.
- **Version name never goes below an earlier build** (change under `DevCycleCraft/app-versioning`, 💡, registered 2026-12-02). Correction: the versionCode did go **up** (3013 → 3021); only the MinVer version name went down (`.236` → `.79`). The spec is not written; the open questions for Helder are in its README.
- REQ-ITS-07 — governed `AutocompleteField` change: needs the four gates of `component-change-governance.md`, own task.
- Legal review of the data sources (YouTube oEmbed, iTunes Search API, MusicBrainz).

## Files modified this session (latest part)
- `changes/2026-12-02-shared-video-…/README.md` (new), `BACKLOG.md` and `MyVocaList.sln` (by `backlog_gen.py register`) — commit `f5e0800f`.
- BUG-094/095 code and tests — commits `6d656d6c`, `95570030`, task-log `23bf580b`.
