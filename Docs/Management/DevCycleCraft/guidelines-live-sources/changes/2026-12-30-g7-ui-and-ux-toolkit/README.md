---
id: g7-ui-and-ux-toolkit
title: G7 UI and UX toolkit
status: ✅ Done
target: 2026-12-30
section: DevCycleCraft
parent: guidelines-live-sources
goal: Add design critique, accessibility review and screen generation tools for our own app.
gate: waits for G2 and G3; the Stitch key comes from Helder
closed: 2027-01
kind: change
---

# G7 UI and UX toolkit

Rule, source table and findings: `Docs/Management/DevCycleCraft/guidelines-live-sources/README.md`.

**Owns:** `.claude/skills/`, `.claude/commands/`, `DESIGN.md`, `.mcp.json`
**After:** G2, G3

## Scope

- Vendor `design-critique`, `accessibility-review` and `ux-copy` from Anthropic's `design` plugin after a licence check.
- Add `/sln-ux-review`: phone screenshot, critique, accessibility, MD3 check, ranked findings. Our 48dp target wins over 44px.
- Add the Stitch MCP. Its output is a visual reference, never MAUI code.
- Build `DESIGN.md` from `MaterialColors.xaml` and `MaterialStyles.xaml`.

## Done when

A review of the Venues page exists; Stitch returns one screen in our colours once the key exists.

## Result (2026-12-30)

- Vendored `design-critique`, `accessibility-review`, `ux-copy` (Apache-2.0; identical to Anthropic's public repository).
- `/sln-ux-review` added.
- `DESIGN.md` is generated from the XAML by `.claude/scripts/design_md.py`; Google's linter reports 0 errors and 0 warnings.

**Stitch (2027-01-01):** works with Helder's key. Test project "MCP connection test", one "Venues" screen with invented data, no quota information returned. Stitch rebuilt the palette from `primary` (for example `primary-container` became `#ffb1c0` instead of `#ff4c83`) and changed the font, so its output shows layout only.

**First review (2027-01-01):** `/sln-ux-review` ran on the queue screens instead of Venues, with 27 ranked findings: `BusinessFeatures/queue-management/changes/2026-12-30-q2-ux-critique-of-the-queue-screens/ux-review.md`.
