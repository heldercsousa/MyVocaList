# MyVocaList — Product Backlog

> Generated view of the active items, ordered by target. Each row comes from the item's `README.md` frontmatter: **never hand-edit a row** (the next `regen` overwrites it; pre-commit blocks a stale file). Goal, gate and folder of an item are in its `README.md`. Agents do not read this file: they run `python .claude/scripts/backlog/backlog_gen.py query --status "🟡,🟢"`. Closed items: `backlog-archive/`. Post-MVP items: `BACKLOG-POST-MVP.md`. Commands, frontmatter rules and status meanings: `.claude/library/backlog-generator.md`.

Statuses: 💡 Pending → 📋 Spec → 🗺️ Plan → 🟢 Ready → 🟡 In Progress → ✅ Done · 🔵 Deferred · 🔴 Blocked

## Business Features

<!-- BACKLOG:GENERATED:BEGIN business-features -->
| Target | Feature | Status |
|--------|---------|--------|
| — | **Artists & Songs Catalog** | 🟡 In Progress |
| 2026-11-11 | ↳ Discuss showing long song titles in list items (MD3-compliant, secondary text line) | 💡 Pending |
| 2026-11-11 | ↳ Discuss: song identity by lyric, version de-duplication and richer online song data | 💡 Pending |
| 2026-11-12 | ↳ Artists list rows: catalog action moves into the overflow menu | 💡 Pending |
| 2026-11-12 | ↳ Songs list rows: YouTube action moves into the overflow menu, checkbox moves leading | 💡 Pending |
| 2026-11-16 | ↳ Online song search in the Songs list: one tap saves a thin song row | 💡 Pending |
| 2026-11-17 | ↳ Remote and local field searches show a loading indicator | 💡 Pending |
| 2026-11-21 | ↳ Artist catalog: add cover songs by hand (catalog picker) | 💡 Pending |
| 2026-11-21 | ↳ Online catalog browsing: popular-now cards, artist profile, read-only song view | 💡 Pending |
| 2026-11-26 | ↳ Song form: the Artist field shows no suggestions | 💡 Pending |
| 2026-11-27 | ↳ TapToEditField/AutocompleteField: first keystroke stays editing, dropdown below field, visible caret | 🟡 In Progress |
| 2026-12-02 | ↳ Songs list shows another song's image | 💡 Pending |
| 2026-12-10 | ↳ Songs picked online lock title and artist and fetch lyrics on first open | 💡 Pending |
| 2026-12-17 | ↳ Idea: list options button (three dots or gear) on the Songs list with Order, Group and List type | 💡 Pending |
| 2026-12-17 | ↳ Idea: Songs list grouped by artist or not grouped | 💡 Pending |
| 2026-12-17 | ↳ Idea: Songs list order by song title, by artist then title, or by discography release order and track order | 💡 Pending |
| 2026-12-17 | ↳ Idea: Songs list type Table or Cards (Spotify-like), with Table as today's look kept as an option | 💡 Pending |
| 2026-12-17 | ↳ Research and chat first: how list screens present songs (benchmark of Spotify-style layouts) and which options the user can set | 💡 Pending |
| — | **Queue Entry Point Redesign — QueuePage as CRUD event list** | 🟡 In Progress |
| 2026-11-19 | ↳ Catalog as an auto-filled grouped grid, filled from karaoke participations | 💡 Pending |
| 2026-12-30 | ↳ Q1 Compare our custom components with Syncfusion built-ins | 🟡 In Progress |
| 2026-12-30 | ↳ Q2 UX critique of the queue screens | 🟡 In Progress |
| 2026-12-30 | ↳ Q3 Redesign directions for the queue screens | 💡 Pending |
| — | | 🏁 **MVP release** |
| — | **Music sourcing strategy — song data / lyrics / video / Bandokê / BYO audio** | 💡 Pending |
| 2026-11-27 | ↳ Share-to-song form, YouTube video titles and thumbnails, artist photo adoption and song image fallback | 💡 Pending |
| 2026-11-28 | ↳ CRITICAL: song data sources need a legal review and alternatives - never depend on one source | 💡 Pending |
| 2026-11-28 | ↳ Song title suggestions come from the iTunes Search API, ranked by popularity | 🟡 In Progress |
| 2026-12-02 | ↳ Feedback when a shared video is added to a song | 🟡 In Progress |
| 2026-12-02 | ↳ Find more YouTube videos for a song from the song form | 🟡 In Progress |
| 2026-12-10 | ↳ Drop MusicBrainz and use one consistent song image source | 🟡 In Progress |
| 2026-12-14 | ↳ Shared video: title and artist in either order, without title noise | 📋 Spec |
| 2026-12-14 | ↳ Videos that cannot play in the app are refused | 📋 Spec |
| — | **Cross-cutting** | — |
| 2026-12-02 | ↳ Unsaved-changes guard on navigation | 🟡 In Progress |
| 2026-12-19 | ↳ Person delete blocked by queue history | 💡 Pending |
| 2027-01-02 | ↳ Form fixes found in the 2027-01-02 phone check | 💡 Pending |
<!-- BACKLOG:GENERATED:END business-features -->

---

## Dev Cycle Craft

> Infrastructure, tooling, architecture, and process improvements that support business feature delivery.

<!-- BACKLOG:GENERATED:BEGIN dev-cycle-craft -->
| Target | Activity | Status |
|--------|----------|--------|
| 2027-01-01 | **Test suite reduction** | 🟡 In Progress |
| 2027-01-01 | ↳ Remove production code nobody calls | 💡 Pending |
| 2027-01-01 | ↳ Tests for risky behaviour that has none | 💡 Pending |
| — | Large-volume data stress test (1–2 year seed) | 💡 Pending |
| — | Play Store + Samsung Galaxy Store pre-submission compliance | 💡 Pending |
| 2026-11-22 | ↳ Early-version notice in the app inviting feedback and suggestions | 💡 Pending |
| — | Full pre-release mobile testing checklist (all categories) | 💡 Pending |
| 2026-12-31 | ↳ Typing an option's exact text and pressing Enter skips the pick | 💡 Pending |
| 2027-01-01 | ↳ Split the shared CRUD list code (CrudListViewModelBase and CrudListView) into smaller focused types | 🟡 In Progress |
| 2027-01-02 | **UX and UI review of the whole app** | 💡 Pending |
| 2027-01-02 | ↳ R1 Review navigation and consistency across the app | 💡 Pending |
| 2027-01-02 | ↳ R2 Review the list screens | 💡 Pending |
| 2027-01-02 | ↳ R3 Review the form screens | 💡 Pending |
| 2027-01-02 | ↳ R4 Review the secondary screens | 💡 Pending |
| 2027-01-02 | ↳ R5 Review accessibility across the app | 💡 Pending |
| 2027-01-02 | ↳ R6 Rank all findings and propose the next steps | 💡 Pending |
| 2027-01-02 | ↳ Queue actions sheet can offer Edit and Delete for the wrong event state | 💡 Pending |
| 2027-01-02 | ↳ Pull-to-refresh spinner stays on when the refresh fails | 💡 Pending |
| 2027-01-02 | ↳ FloatingToolbar: remove the unused action slots | 💡 Pending |
| — | ↳ CRUD list app bar in selection mode: Songs shows title plus count, the other lists only the count | 💡 Pending |
| — | ↳ ListItem: empty slots not rendered, content fills the freed width; spacing aligned to MD3 List - Common tokens | 💡 Pending |
| 2026-12-02 | ↳ Version name never goes below an earlier build | 💡 Pending |
| 2026-12-12 | ↳ Evaluate AGENTS.md and where agent guidelines should live | 💡 Pending |
| 2026-12-18 | ↳ Replace cascade delete across the infra layer with a less destructive behavior | 💡 Pending |
| 2026-12-21 | ↳ AutocompleteField suggestion popup covers sibling actions in the Add singer sheet | 💡 Pending |
| 2027-01-02 | ↳ List page fixes found in the 2027-01-02 phone check | 💡 Pending |
| 2027-01-02 | ↳ Screen reader labels for input fields and row checkboxes | 💡 Pending |
<!-- BACKLOG:GENERATED:END dev-cycle-craft -->
