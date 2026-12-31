---
id: g1-source-order-rule
title: G1 Source order rule
status: ✅ Done
target: 2026-12-30
section: DevCycleCraft
parent: guidelines-live-sources
goal: Write the source order, the default source per subject and the Syncfusion gate into the always-loaded rules.
closed: 2026-12
kind: change
---

# G1 Source order rule

Rule, source table and findings: `Docs/Management/DevCycleCraft/guidelines-live-sources/README.md`.

**Owns:** `CLAUDE.md`, `.claude/rules/*`
**After:** none

## Scope

- Put the source order, a short source table and the Syncfusion gate in `workflow.md` Rule 6; `CLAUDE.md` points to it.
- Replace the "stop and wait" MCP rule: report the outage, then use the next source.
- Keep `CLAUDE.md` under 200 lines.

## Done when

Rule 6 names every MCP; the always-loaded size grows as little as possible.
