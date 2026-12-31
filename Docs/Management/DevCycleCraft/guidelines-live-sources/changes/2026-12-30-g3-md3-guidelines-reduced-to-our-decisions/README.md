---
id: g3-md3-guidelines-reduced-to-our-decisions
title: G3 MD3 guidelines reduced to our decisions
status: ✅ Done
target: 2026-12-30
section: DevCycleCraft
parent: guidelines-live-sources
goal: Replace the copied MD3 facts with one file of our decisions and deviations.
gate: waits for G6
closed: 2026-12
kind: change
---

# G3 MD3 guidelines reduced to our decisions

Rule, source table and findings: `Docs/Management/DevCycleCraft/guidelines-live-sources/README.md`.

**Owns:** `.claude/library/m3-*.md`, `ux-patterns.md`, `theme-locale.md`
**After:** G6

## Scope

Label every section of the owned files *keep*, *living example*, *source link* or *delete*, apply it, and record the
table here for Helder to review. Keep the `##` headings that other files link to, or fix those links.
Never delete a project decision, a known trap or a Helder ruling.
- Merge the five `m3-*.md` files into `m3-components.md`.
- Fix the MD3 errors listed in the parent.

## Done when

No generic MD3 value is left without being our decision or deviation.

## Result (2026-12-30): sections that were not simply kept

| File § Section | Label | Why |
|---|---|---|
| components § Type scale, tokens | living example | `MaterialStyles.xaml`, `MaterialColors.xaml` |
| components § BottomSheetTitle history, index table | delete | History; no section files left |
| appbars § Small, Search, input slot, files | living example | Values are in the XAML; behaviour rules kept |
| lists § Terminology, variants, typography, presets, padding | living example | `ListItem.xaml(.cs)` and presets |
| lists § Checkbox placement | keep | Our rule; the false MD3 quote is gone |
| toolbar § Spec, colours, anatomy | living example | XAML; the hex values were stale |
| emptystate, filter chip | living example | `EmptyState.xaml`, `ArtistsPage.xaml` |
| ux § Touch targets, empty state, badge | living example | Styles and components show it |
| ux § Validation timing, contextual bar | delete | Duplicate; retired |
| theme § Setup, colour system, typography, styles | living example | The token table was wrong: it still listed the Indigo palette |

Sizes: five `m3-*.md` files 22,412 → about 6,700 bytes in one file; `ux-patterns.md` 5,440 → 2,876; `theme-locale.md` 5,458 → 1,601.

## For Helder

1. **Search bar** differs from MD3 in margin (16dp; MD3 24dp, 12dp when focused) and colour (`SurfaceContainerLow`; MD3 surface container high). Align it or keep it?
2. **Toolbar colours** were chosen for the Indigo theme. Re-check them with "Karaoke Neon".
3. **Checkbox on the left** for rows with an action button: no page seen does this. Is the rule still wanted?
4. **Haptic feedback on long press** is in the guide, but no code does it.
5. **Stale comments** in `FloatingToolbar.xaml(.cs)` (selected colour, bottom margin) and in the header of `MaterialColors.xaml` (Indigo).
