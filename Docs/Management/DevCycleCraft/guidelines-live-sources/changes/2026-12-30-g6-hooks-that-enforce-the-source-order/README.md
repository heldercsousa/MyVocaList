---
id: g6-hooks-that-enforce-the-source-order
title: G6 Hooks that enforce the source order
status: ✅ Done
target: 2026-12-30
section: DevCycleCraft
parent: guidelines-live-sources
goal: Block web searches made before the MCPs, new workaround code in the UI, and UI edits made without a source.
gate: waits for G1
closed: 2026-12
kind: change
---

# G6 Hooks that enforce the source order

Rule, source table and findings: `Docs/Management/DevCycleCraft/guidelines-live-sources/README.md`.

**Owns:** `.claude/scripts/`, `.claude/settings.json`, `.claude/exception-registry.md`, `workflow-hooks-invariant.md`
**After:** G1

## Scope

- **A. MCP before web:** `WebSearch`, `WebFetch`, the `web-fetch` agent and Playwright CLI calls to documentation sites are blocked until the matching MCP was tried on that topic in the last few minutes. A failed attempt unlocks the next source and asks for an outage notice. Other topics pass.
- **B. Workaround patterns:** edits under `MyVocaList/UI/` may not add `GetVisualTreeDescendants`, off-screen `ToHandler`, native handler overrides or `DispatchDelayed` without a registry entry. Existing uses are listed as debt of F2 and F3.
- **C. Source before UI edits:** a XAML edit needs one source opened in the session; a new shared component needs a Syncfusion lookup. ITF edits are exempt.
- A script failure never blocks work.

## Done when

Unit tests per gate, plus a replay of the `SfAutocomplete` web search from the main agent and a subagent.
