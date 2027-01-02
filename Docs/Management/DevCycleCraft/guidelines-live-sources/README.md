---
id: guidelines-live-sources
title: **Guidelines from live sources, enforced by hooks, plus a UI/UX toolkit**
status: ✅ Done
target: 2026-12-30
section: DevCycleCraft
goal: Guideline files keep only our own decisions and point to living examples or official docs. Hooks enforce the source order. A UI/UX toolkit then supports critique and design.
pointer: DevCycleCraft/guidelines-live-sources/
closed: 2027-01
order: 176
kind: feature
---

# Guidelines from live sources

Approved by Helder on 2026-12-30, with advance approval for every step. Children: G1–G8 (`changes/` below),
F1–F3 under `autocomplete-component`, Q1–Q3 under `queue-management`.

**Order:** G1 → G6 → (G2, G3, G4, G5 in parallel) → G7 → G8. F1 → F2, and F3, fit in after G6.
Q1–Q3 wait for G7 and run in a fresh chat.

## The rule

Source order; stop at the first level that answers the question:

1. **This solution:** a similar screen or component, plus our own rules, unless that example is due for replacement.
2. **Syncfusion built-in.**
3. **Official docs through MCPs and skills.**
4. **Web search:** the last option, allowed only after the matching MCP was tried for that question.

| Subject | 1st | 2nd | 3rd | Skill |
|---|---|---|---|---|
| Syncfusion Toolkit | Context7 `/syncfusion/maui-toolkit` | `sf-maui-mcp` | Installed package docs | `myvocalist-coding` |
| Syncfusion licensed suite | `sf-maui-mcp` | Installed package docs | – | `myvocalist-coding` |
| MD3 | Context7 `/websites/m3_material_io` | Playwright CLI on m3.material.io | – | `playwright-cli` |
| .NET MAUI | Context7 | Microsoft Learn MCP | – | `maui-current-apis` |
| C#, .NET, DI | Microsoft Learn MCP | Context7 | – | `modern-csharp-coding-standards`, `dependency-injection-patterns` |
| EF Core, SQLite | Context7 | Microsoft Learn MCP | – | `efcore-patterns`, `database-performance` |
| Tests | Context7 | Microsoft Learn MCP | – | `maui-unit-testing` |
| SDD theory | Context7 `/github/spec-kit` | – | – | `superpowers:brainstorming`, `superpowers:writing-plans` |
| Our database schema | SQLite MCP | – | – | – |
| Any other library | Context7 | – | – | – |

- **Installed package docs:** the XML files under `~/.nuget/packages/syncfusion.maui.*/<version>/lib/`. Offline, and exactly our version.
- **MCP down:** report it, then use the next source.
- **Syncfusion gate:** never recreate or adapt what Syncfusion offers without a written comparison of gain against effort. No hand-built Expressive animation.
- **Guideline files hold only** our decisions, our deviations with reasons, known traps, and links to living examples.

## Findings (2026-12-30)

- **MD3 copies have drifted.** Context7 is good for guidance but missed list heights and type tokens, so the Playwright CLI stays as second source.
- **SDD text is mostly our own process.** Spec Kit has no backlog, `changes/` folders or roles. Only theory can go.
- **C#:** code blocks are 416 of 4,140 library lines (10%). Prose costs more.
- **Written rules are not enforcement.** Claude Code docs: CLAUDE.md files "aren't enforced configuration"; a PreToolUse hook blocks. Rule 6 already said "Context7 first" and was still broken during this analysis.
- **`sf-maui-mcp` returned error 403 on all three searches** (Syncfusion's server side). Context7 has no trustworthy entry for the licensed suite.

Errors found in our files:

| File | Problem | Source |
|---|---|---|
| `m3-floating-toolbar.md` | Says Syncfusion has no floating toolbar; it documents `SfToolbar` and `SfOverlayToolbar` | help.syncfusion.com/maui/toolbar |
| Queue design and `QueueLivePage.xaml` | Bottom app bar is "no longer recommended"; the docked toolbar replaces it | m3.material.io/components/toolbars/specs |
| `m3-appbars.md` | Search bar margin is 24dp unfocused and 12dp focused, not 16dp; the colour is probably wrong too | m3.material.io/components/search/specs |
| `m3-lists.md` | "Primary actions go LEFT" is shown as an MD3 quote; not in the list pages captured | m3.material.io/components/lists |
| `m3-lists.md`, `m3-components.md` | Disagree on the overline weight | – |
| `crud-checklists.md` | Still requires the retired `OpenSearchCommand` | `crud-appbar-list-toolbar.md` |

## Status (2026-12-31)

G1 to G8 and F1 to F3 are done. F2 and F3 passed the phone check on 2027-01-02; TalkBack speech and iOS were not checked. Stitch works, for layout ideas only. The first `/sln-ux-review` covered the queue screens (Q2); no other screen has been reviewed yet.
