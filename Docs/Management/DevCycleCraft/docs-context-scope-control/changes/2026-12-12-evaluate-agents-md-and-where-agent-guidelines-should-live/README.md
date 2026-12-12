---
id: evaluate-agents-md-and-where-agent-guidelines-should-live
title: Evaluate AGENTS.md and where agent guidelines should live
status: 💡 Pending
target: 2026-12-12
parent: docs-context-scope-control
goal: Decide whether the agents-file convention of other AI tools, or other places, keep guidelines from being bypassed
kind: change
---

# Evaluate AGENTS.md and where agent guidelines should live

Decide whether the agents-file convention of other AI tools, or other places, keep guidelines from being bypassed


## Question (Helder, 2026-12-12)
Some AI-assisted tools use a file named `AGENTS.md`. Are there better places than `CLAUDE.md` for guidelines, so agents do not bypass them? In earlier Claude Code versions, rules kept only in `CLAUDE.md` were sometimes ignored; adding rules, commands, skills and agents made this much rarer.

## Starting points (checked in the Claude Code docs on 2026-12-12)
- The docs describe `CLAUDE.md` and rules files as context, not enforced configuration. Hooks and permissions enforce.
- `AGENTS.md` files are loaded as project instructions (memory page, AGENTS.md section). The details of when were not read. The repo has no `AGENTS.md` today.
- The built-in Explore and Plan subagents start without `CLAUDE.md`; path-scoped rules still load when they work with matching files.
