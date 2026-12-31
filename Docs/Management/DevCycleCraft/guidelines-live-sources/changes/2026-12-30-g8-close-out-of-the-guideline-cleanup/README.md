---
id: g8-close-out-of-the-guideline-cleanup
title: G8 Close-out of the guideline cleanup
status: ✅ Done
target: 2026-12-30
section: DevCycleCraft
parent: guidelines-live-sources
goal: Update the indexes, fix dead links and measure the result.
gate: waits for G2 to G7
closed: 2026-12
kind: change
---

# G8 Close-out of the guideline cleanup

Rule, source table and findings: `Docs/Management/DevCycleCraft/guidelines-live-sources/README.md`.

**Owns:** `.claude/skills/myvocalist-coding/SKILL.md`, `.claude/library/project-governance-reference.md`
**After:** G2–G7

## Scope

- Route the skill map and lookup table to the new files.
- Check every link to a removed file or section with two methods.
- Record sizes before (255,215 bytes in `.claude/library`) and after.

## Done when

No dead links; sizes recorded.

## Result (2026-12-30)

| Measure | Before | After |
|---|---|---|
| `.claude/library` | 255,215 bytes, 46 files | 186,231 bytes, 40 files (27% smaller) |
| Always-loaded rules and `CLAUDE.md` | 26,589 bytes | 28,078 bytes (the source table in Rule 6) |

- Links, headings and code paths named in the guideline files were checked by script: no dead ones left. One old dead link in `orchestrator.md` was fixed.
- Old specs and plans under `Docs/` still name removed files. They are history and stay as they are.
- `session-ops.md`, `workflow-rule-2.md` to `-5.md` and `component-safety-gate.md` were outside this cleanup. They are our own process, about 60 KB.
