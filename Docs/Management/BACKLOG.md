# MyVocaList — Product Backlog

> Generated view of the active items, ordered by target. Each row comes from the item's `README.md` frontmatter: **never hand-edit a row** (the next `regen` overwrites it; pre-commit blocks a stale file). Goal, gate and folder of an item are in its `README.md`. Agents do not read this file: they run `python .claude/scripts/backlog/backlog_gen.py query --status "🟡,🟢"`. Closed items: `backlog-archive/`. Post-MVP items: `BACKLOG-POST-MVP.md`. Commands, frontmatter rules and status meanings: `.claude/library/backlog-generator.md`.

Statuses: 💡 Pending → 📋 Spec → 🗺️ Plan → 🟢 Ready → 🟡 In Progress → ✅ Done · 🔵 Deferred · 🔴 Blocked

## Business Features

<!-- BACKLOG:GENERATED:BEGIN business-features -->
| Target | Feature | Status |
|--------|---------|--------|
| — | **Artists & Songs Catalog** | 🟡 In Progress |
| 2026-11-11 | ↳ Discuss showing long song titles in list items (MD3-compliant, secondary text line) | 💡 Pending |
| 2026-11-11 | ↳ Discuss: song identity by lyric, version de-duplication and richer Deezer data in the song UX | 💡 Pending |
| 2026-11-12 | ↳ Artists list rows: catalog action moves into the overflow menu | 💡 Pending |
| 2026-11-12 | ↳ Songs list rows: YouTube action moves into the overflow menu, checkbox moves leading | 💡 Pending |
| 2026-11-13 | ↳ Backfill Deezer images for songs and artists saved before the artwork item | 💡 Pending |
| 2026-11-16 | ↳ Songs list searches Deezer: one tap saves a thin song row, lyrics copy with edit mark | 💡 Pending |
| 2026-11-17 | ↳ Remote and local field searches show a loading indicator | 💡 Pending |
| 2026-11-21 | ↳ Artist catalog: add cover songs by hand (catalog picker) | 💡 Pending |
| 2026-11-21 | ↳ Deezer browse: popular-now cards, artist profile with discography and top hits, read-only Deezer song view | 💡 Pending |
| 2026-11-26 | ↳ Song form: the Artist field shows no suggestions | 💡 Pending |
| 2026-11-27 | ↳ TapToEditField/AutocompleteField: first keystroke stays editing, dropdown below field, visible caret | 🟡 In Progress |
| 2026-12-02 | ↳ Songs list shows another song's image | 💡 Pending |
| 2026-12-02 | ↳ Shorter image helper text and automatic downscale to 512x512 | 💡 Pending |
| — | **Queue Entry Point Redesign — QueuePage as CRUD event list** | 💡 Pending |
| 2026-11-19 | ↳ Catalog as an auto-filled grouped grid, filled from karaoke participations | 💡 Pending |
| — | | 🏁 **MVP release** |
| — | **Music sourcing strategy — Deezer / LRCLIB / YouTube / Bandokê / BYO Audio** | 💡 Pending |
| 2026-11-22 | ↳ Deezer vs MusicBrainz — systematic comparison with pros and cons | 💡 Pending |
| 2026-11-27 | ↳ Share-to-song form, YouTube video titles and thumbnails, artist photo adoption and song image fallback | 💡 Pending |
| 2026-11-28 | ↳ CRITICAL: song data sources need a legal review and alternatives - never depend on one source | 💡 Pending |
| 2026-11-28 | ↳ Song title suggestions come from the iTunes Search API, ranked by popularity | 🟡 In Progress |
| 2026-12-02 | ↳ Shared YouTube link is attached to the open song form instead of the matching song, and saved without Save | 🟡 In Progress |
| 2026-12-02 | ↳ Shared link is saved to the database at once in edit mode | 🟡 In Progress |
| 2026-12-02 | ↳ Song form keeps stale data after Leave on the unsaved-changes sheet | 🟡 In Progress |
| 2026-12-02 | ↳ Feedback when a shared video is added to a song | 💡 Pending |
| 2026-12-02 | ↳ Find more YouTube videos for a song from the song form | 💡 Pending |
| 2026-12-02 | ↳ Shared video: title and artist read from YouTube, and a stored song with the same title and artist is opened | 🟡 In Progress |
| 2026-12-02 | ↳ Show the video version in the song's YouTube URL list | 💡 Pending |
| — | **Cross-cutting** | — |
| 2026-12-02 | ↳ Unsaved-changes guard on navigation | 💡 Pending |
<!-- BACKLOG:GENERATED:END business-features -->

---

## Dev Cycle Craft

> Infrastructure, tooling, architecture, and process improvements that support business feature delivery.

<!-- BACKLOG:GENERATED:BEGIN dev-cycle-craft -->
| Target | Activity | Status |
|--------|----------|--------|
| — | Large-volume data stress test (1–2 year seed) | 💡 Pending |
| — | Play Store + Samsung Galaxy Store pre-submission compliance | 💡 Pending |
| 2026-11-22 | ↳ Early-version notice in the app inviting feedback and suggestions | 💡 Pending |
| — | Full pre-release mobile testing checklist (all categories) | 💡 Pending |
| — | ↳ CRUD list app bar in selection mode: Songs shows title plus count, the other lists only the count | 💡 Pending |
| — | ↳ ListItem: empty slots not rendered, content fills the freed width; spacing aligned to MD3 List - Common tokens | 💡 Pending |
| 2026-12-02 | ↳ Version name never goes below an earlier build | 💡 Pending |
<!-- BACKLOG:GENERATED:END dev-cycle-craft -->
