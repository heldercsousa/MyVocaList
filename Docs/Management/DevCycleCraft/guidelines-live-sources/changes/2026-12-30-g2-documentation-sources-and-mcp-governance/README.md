---
id: g2-documentation-sources-and-mcp-governance
title: G2 Documentation sources and MCP governance
status: ✅ Done
target: 2026-12-30
section: DevCycleCraft
parent: guidelines-live-sources
goal: Bring the MCP guidance in line with the source order, with the Syncfusion outage and its fallback.
gate: waits for G6
closed: 2026-12
kind: change
---

# G2 Documentation sources and MCP governance

Rule, source table and findings: `Docs/Management/DevCycleCraft/guidelines-live-sources/README.md`.

**Owns:** `.claude/library/mcp-governance.md`, `.claude/library/constraints-reference.md`, `.claude/library/workflow-rules-6-7-8.md`, `.mcp.json`
**After:** G6

## Scope

- Document the 403 and the package-docs fallback.
- Make the Playwright CLI the default browser; the MCP is the fallback.
- Review and approve the Stitch entry (key from `STITCH_API_KEY`, invented data only) and update the old Stitch and Figma notes.
- Remove superseded guidance.

## Done when

No line contradicts Rule 6.

## Result (2026-12-30)

- `mcp-governance.md` rewritten around the servers: approved list, outages and fallback, answer size, Playwright CLI first, Stitch. Removed: activation choreography and "emerging patterns" from before deferred tool loading.
- `workflow-rules-6-7-8.md` Rule 6 now points to the rule. Broken markup in `constraints-reference.md` repaired.
- `stitch` is in `.mcp.json`, disabled until `STITCH_API_KEY` exists.
