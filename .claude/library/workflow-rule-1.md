# Development Workflow — Reference — Rule 1 — Spec-First (full detail)

> Index + never-miss rules: `workflow-reference.md`.

## Rule 1 — Spec-First

Read the feature's `design.md` before implementation code (`workflow.md § Rule 1`). Spec versus code conflicts: `CLAUDE.md § Development Methodology`. Never fix code and leave the spec describing something that no longer exists.

Spec files: `requirements.md`, `design.md`, `tasks.md`. How to write them: `spec-writing-guide.md`.

### Spec decision table — ceremony, scope, and required artifacts

| Task or signal | Spec / required artifacts |
|----------------|---------------------------|
| Typo, comment, single-file cosmetic (< 15 min) | None; descriptive commit message |
| Bug fix (any); docs/rules/config update (< 30 min) | No spec; commit message (`workflow.md § Bug Fix Pattern`) |
| 1 file, no interface change, < 1 h; reversible one-file change | No spec; commit message, plus `tasks.md` entry only if tracked in an active plan |
| Multi-file within one layer, 1–2 h | No spec; `tasks.md` + design notes in commit |
| ≥ 2 layers (Domain, Infra, Services, UI) **or** > 2 h; any new feature | **Full:** all three spec files, no exceptions |
| Multi-session (> 8 h) | Full + `decisions.md` |
| Architectural change (new pattern, dependency, schema) | Full + Helder sign-off |
| Non-trivial refactor (cross-layer, affects interfaces) | `design.md` + `tasks.md` |
| New repository interface | `design.md` + update `requirements.md` |
| Public contract change (DTO, interface signature) | `design.md`; flag downstream consumers in `tasks.md` |
| "Where should this logic live?" | Stop; write a `design.md` |
| Spike / discovery | `findings.md` |

**When in doubt, write a spec.**

### New feature workflow

Item `README.md` frontmatter is the source of truth for sequencing; `BACKLOG.md` is its generated view. The main agent (not subagents) sets status with `backlog_gen.py status <ID> "<status>"`, never by editing a row.

0. **Identify** — `backlog_gen.py query --status "🟢,💡"`; highest-priority `🟢 Ready` Business Features item, else the next `💡 Pending`
1. **Brainstorm** — `superpowers:brainstorming`; status `📋 Spec`
2. **Write spec** — first check it against CLAUDE.md's non-negotiables; write all three files; Helder approves; status `🗺️ Plan`
3. **Write plan** — `superpowers:writing-plans`; Helder approves; status `🟢 Ready`
4. **Implement** — delegate to a subagent (Rule 2); status `🟡 In Progress`
5. **Phase-gate review** — `/sln-review` after each phase before the next. On ship: `backlog_gen.py status <ID> "✅ Done" --closed YYYY-MM`; the row moves to `backlog-archive/` by itself, never by hand.

### Proactive BACKLOG triage — Untracked work

**Unregistered work gets an item folder before proceeding:** a DevCycleCraft activity (tooling, process rule, infrastructure), a feature idea Helder mentions even informally, a process gap, or a constraint, investigation or one-off fix that took material effort. Check with `backlog_gen.py query`.

**Format — never hand-write a row.** Which path you take depends on the kind:

**Bug or change** — `register` does it all:

```bash
python .claude/scripts/backlog/backlog_gen.py register \
    --parent <parent-id> --kind <bug|change> [--severity <Critical|Major|Minor>] \
    --title "…" --goal "…" [--gate "…"] [--section BusinessFeatures|DevCycleCraft]
```

`--parent`, `--kind`, `--title` and `--goal` are required. `--kind` accepts **only `bug` or
`change`**. The command creates the folder, its `README.md` frontmatter, the `.sln` entry, and
regenerates the row.

**Feature, activity, milestone or group** — `register` does **not** support these kinds. Create the
item folder and its `README.md` frontmatter by hand (schema: `spec-writing-guide.md § Item folder
file set + frontmatter`), add the `.sln` entry, then run `backlog_gen.py regen`. Set `status:`
directly in the frontmatter — `register` has no `--status` flag; `backlog_gen.py status <ID>
"<status>"` changes it afterwards.

### Spec quality gate (mandatory before implementation)

**No subagent may be dispatched to implement a feature until this gate is passed:**

- [ ] All user stories have at least one acceptance criterion in Given/When/Then or EARS format
- [ ] "Out of Scope" section is present and non-empty
- [ ] Domain Vocabulary defines every domain term used in the spec
- [ ] Validation rules cover all input fields and business constraints
- [ ] `design.md` includes all interface signatures (not just names)
- [ ] `design.md` lists all layers affected
- [ ] Invariants & Postconditions are documented
- [ ] No acceptance criterion is vague or untestable
- [ ] Spec quality four-gate has been applied (below)
- [ ] Helder has reviewed and approved the spec

### Spec quality four-gate review

1. **Correctness** — matches what Helder described; no hallucinated requirements
2. **Completeness** — every story has a criterion; error paths covered
3. **Consistency** — requirements and design agree
4. **Testability** — a test can be written from every criterion without asking questions

### Spike validation task pattern

A spike is a time-boxed exploration when the right approach is genuinely unknown: an unused library integration, two approaches that need trying, an unknown API/MCP response shape, or an unquantified performance concern. It produces findings, not production code.

**Spike task format in `tasks.md`:**
```markdown
- [ ] **[SPIKE] Validate [approach/library/integration]**
  - Time-box: [30 min | 60 min | 2 hours — hard stop]
  - Question: [one sentence: what must the spike answer?]
  - Success criterion: [what finding would confirm the approach is viable?]
  - Failure criterion: [what finding would reject the approach?]
  - Artifact: `Docs/Management/[section-or-filing-dir]/[feature]/findings.md`
  - Files owned: throwaway only — no production code created or modified
  - Demo: N/A (spike produces findings, not user-facing behavior)
```

**Spike rules:**
1. Spike code is throwaway — no production files may be edited
2. The time-box is a hard stop
3. If the spike's success criterion is met: proceed to spec writing using findings
4. If the spike's failure criterion is met: escalate to Helder; do not unilaterally choose an alternative
5. A spike that ends without clear findings must be documented as `inconclusive` with a recommendation

**After the spike:** Main agent reads `findings.md` and updates the spec before any implementation tasks are dispatched. See `.claude/library/session-ops.md` for the findings file format.

### Discovery mode

Run a spike, delete its code, then write the spec from `findings.md`. Do not skip spec-writing because "we already know the solution."

### Bug fix pattern — commit message as spec

See `workflow.md § Bug Fix Pattern`.

### Brownfield rule — spec new code only

Spec only code you are about to write or significantly change.

### When to update specs (Spec-Anchored maintenance)

- **Update:** new requirement; a bug fix reveals a missing error path; a design decision changes (update before committing the code); review finds spec/code divergence; a new constraint affects behaviour.
- **Do not update:** internal refactor with no observable change; renames or moves within a layer; tests for already-specified behaviour.

Shipped specs: `spec-writing-guide.md § Spec versioning discipline`.
