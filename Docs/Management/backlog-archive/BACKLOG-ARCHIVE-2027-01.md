# BACKLOG Archive — 2027-01

> Closed backlog rows completed in 2027-01, moved out of `Docs/Management/BACKLOG.md`. Rows use the slim PO template: Goal + one-sentence outcome + pointer. **Past BUG-NNN / feature lookups must grep all `backlog-archive/` files.**

## Business Features

<!-- BACKLOG:GENERATED:BEGIN archive-business -->
| Target | Feature/Item | Status | Notes |
|--------|--------------|--------|-------|
| 2026-12-31 | Add singer field locks after the first letter when the sheet is reopened (under: **Queue Entry Point Redesign — QueuePage as CRUD event list**) | ✅ Done | Goal: The Add singer sheet always reopens ready for typing. Today, after one singer was picked, the next opening locks the field after one letter until X is tapped. Pointer: `BusinessFeatures/queue-management/bugs/2026-12-31-BUG-116-add-singer-field-locks-after-the-first-letter-when-the-sheet-is-reopened/`. |
| 2027-01-02 | Back leaves the live queue instead of closing the open sheet (under: **Queue Entry Point Redesign — QueuePage as CRUD event list**) | ✅ Done | Goal: Back closes the sheet that is open on the live queue and stays on the live queue. Today Back leaves the live event while the sheet is still open. Pointer: `BusinessFeatures/queue-management/bugs/2027-01-02-BUG-119-back-leaves-the-live-queue-instead-of-closing-the-open-sheet/`. |
| 2027-01-02 | Ready box on the next singer is nearly invisible and has no label (under: **Queue Entry Point Redesign — QueuePage as CRUD event list**) | ✅ Done | Goal: The next singer's row shows a clearly visible box labelled Ready, and TalkBack announces it with its state. Pointer: `BusinessFeatures/queue-management/bugs/2027-01-02-BUG-120-ready-box-on-the-next-singer-is-nearly-invisible-and-has-no-label/`. |
| 2027-01-01 | All full-screen forms save from the top app bar (under: **Song form — stays full-screen page + AppBar-save pattern**) | ✅ Done | Goal: Artist, Person, Venue and Event forms have Save in the top app bar and no Save or Cancel in the body. Pointer: `DevCycleCraft/crud-form-action-pattern/changes/2027-01-01-all-full-screen-forms-save-from-the-top-app-bar/`. |
<!-- BACKLOG:GENERATED:END archive-business -->

## Dev Cycle Craft

<!-- BACKLOG:GENERATED:BEGIN archive-craft -->
| Target | Feature/Item | Status | Notes |
|--------|--------------|--------|-------|
| 2026-12-30 | **Guidelines from live sources, enforced by hooks, plus a UI/UX toolkit** | ✅ Done | Goal: Guideline files keep only our own decisions and point to living examples or official docs. Hooks enforce the source order. A UI/UX toolkit then supports critique and design. Pointer: `DevCycleCraft/guidelines-live-sources/`. |
| 2026-12-30 | G7 UI and UX toolkit (under: **Guidelines from live sources, enforced by hooks, plus a UI/UX toolkit**) | ✅ Done | Goal: Add design critique, accessibility review and screen generation tools for our own app. Gate: waits for G2 and G3; the Stitch key comes from Helder Pointer: `DevCycleCraft/guidelines-live-sources/changes/2026-12-30-g7-ui-and-ux-toolkit/`. |
| 2027-01-01 | **Test suite reduction** | ✅ Done | Goal: Cut the oversized test suite by about half, keeping every test that catches a real bug. Change the rules that made it grow so it does not grow back. Pointer: `DevCycleCraft/test-suite-reduction/`. |
| 2026-12-30 | F2 Remove proven-unnecessary workarounds from AutocompleteField and TapToEditField (under: **Autocomplete Component — Evaluation, Rebuild & Rollout**) | ✅ Done | Goal: Simplify both shared fields with what the spike proves, without changing their behaviour. Gate: waits for F1 Pointer: `DevCycleCraft/autocomplete-component/changes/2026-12-30-f2-remove-proven-unnecessary-workarounds-from-autocompletefield-and-taptoeditfield/`. |
| 2026-12-30 | F3 Reduce OutlinedTextField to a plain search input (under: **Autocomplete Component — Evaluation, Rebuild & Rollout**) | ✅ Done | Goal: Remove the unused outlined mode, or replace the component if Syncfusion covers the borderless search field. Gate: waits for G6 Pointer: `DevCycleCraft/autocomplete-component/changes/2026-12-30-f3-reduce-outlinedtextfield-to-a-plain-search-input/`. |
| 2027-01-01 | Search bar follows MD3 margin and colour (under: **AppBar / SearchAppBar Interaction Redesign — page-nav pattern + persistent search bar**) | ✅ Done | Goal: Search bar uses MD3 surface container high and 24dp margin, 12dp when focused. Pointer: `DevCycleCraft/appbar-searchbar-redesign/changes/2027-01-01-search-bar-follows-md3-margin-and-colour/`. |
| 2027-01-01 | Floating toolbar uses the MD3 vibrant colour roles (under: Toolbar/FAB vibrant) | ✅ Done | Goal: Vibrant toolbar uses primary container and on primary container, with a readable pressed state. Pointer: `DevCycleCraft/toolbar-fab-vibrant/changes/2027-01-01-floating-toolbar-uses-the-md3-vibrant-colour-roles/`. |
<!-- BACKLOG:GENERATED:END archive-craft -->
