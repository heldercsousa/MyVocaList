---
id: g7-ui-and-ux-toolkit
title: G7 UI and UX toolkit
status: 💡 Pending
target: 2026-12-30
section: DevCycleCraft
parent: guidelines-live-sources
goal: Add design critique, accessibility review and screen generation tools for our own app.
gate: waits for G2 and G3; the Stitch key comes from Helder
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
