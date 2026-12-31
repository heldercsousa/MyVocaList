# Spec-Writing Guide — MyVocaList

> Load when writing `requirements.md`, `design.md` or `tasks.md`. When to write a spec: `workflow-rule-1.md § Spec decision table`.

## Spec language — determinism

**Prohibited** in `requirements.md`, `design.md` and task descriptions: fast, slow, quick, responsive, robust, secure, user-friendly, intuitive, handles gracefully, works correctly, performs well, reasonable, appropriate, suitable, adequate.

Write a measurable threshold: not "handles errors gracefully" but "returns `(false, "message")` on failure; no exception escapes the service boundary". Unknown threshold: `[threshold TBD — establish before implementation starts]`, valid in a draft, **not** in a task dispatched to a subagent. A criterion with a prohibited term is not ready for implementation.

## Acceptance criteria format

One of two formats, each falsifiable (a test must be writable from it):

- **Given / When / Then (And)** — user-facing flows.
- **EARS** — background rules, constraints, invariants: `WHEN [trigger] / WHILE [state] / IF [condition], THEN the system SHALL …`, or `The system SHALL [constraint]`.

## requirements.md — mandatory sections

- **User stories** — "As a [role], I want [action] so that [value]"
- **Acceptance criteria** — at least one per user story
- **Validation rules** — field constraints, business invariants
- **Out of Scope** — explicit list of what the feature does NOT do
- **Domain Vocabulary** — every domain term (e.g. "Round", "Queue Entry", "Absence"); use these exact terms, no synonyms

## design.md — mandatory sections

- **Architecture** — layers affected and how they interact
- **Interfaces** — new or modified service/repository interfaces with signatures
- **Page structure** — screens, navigation flows
- **Interaction flows** — user actions and system responses
- **Invariants & Postconditions** — what holds after every operation
- **Key Decisions** — one entry per significant choice:

  ```
  ### Decision: [short title]
  **Chosen approach:** [what was decided]
  **Alternatives considered:** [what was rejected and why]
  **Reversibility:** [Easily reversible | Reversible with effort | Hard to reverse | Irreversible]
  **Rationale:** [why]
  ```

When they apply:
- **State machine** (entity state transitions): states, transitions, triggers, guards, e.g. `Waiting → Singing → Done | Absent`. Without it, subagents invent their own.
- **Integration contracts** (APIs, MCPs, platform services): request/response, error modes, retry behaviour.

## Item folder file set + frontmatter

Every registered item (feature, activity, change, Critical/Major bug) is a folder whose `README.md` starts with flat `key: value` frontmatter. `register` writes it; agents edit values, never the rendered row.

```yaml
---
id: BUG-050                       # BUG-NNN, or a kebab slug for non-bugs — unique tree-wide
title: "Song form — selecting an artist suggestion does not lock the field"
status: "💡 Pending"              # one of the 8 BACKLOG statuses
severity: Critical                # Critical | Major | Minor — bugs only; Minor must have NO folder
target: 2026-07-21                # registration date; YYYY-MM-DD | YYYY-MM | "—"
section: BusinessFeatures         # BusinessFeatures | DevCycleCraft — the only two legal values; independent of the item's physical folder path (Docs/Management/ has five top-level dirs — see CLAUDE.md § Docs/ Folder Layout)
kind: bug                         # feature | bug | change | milestone | group
parent: artists-songs             # id of the logical parent item; omitted at top level
goal: "…"                         # required — the Goal sentence of the rendered row
gate: "…"                         # optional — the single blocker
pointer: BusinessFeatures/artists-songs/bugs/2026-07-21-BUG-050-suggestion-not-locked/
closed: 2026-07                   # required iff status is terminal (✅ / Superseded / Duplicate)
order: 20                         # optional tie-breaker within a parent
---
```

Parsing is stdlib-only and restricted (NFR-1): no lists, nesting or anchors; anything nested is a validation error naming the key.

`goal`/`gate` are the row's Notes, **mechanically bounded**: ≤ 3 sentences, ≤ ~50 words, exactly one backticked path; no commit hashes, review verdicts, `AC-N`, `N/M green`, token counts or extra file paths. The rest goes in the `README.md` body (no limit). `validate()` aborts regeneration and names the folder.

## spec-changelog.md — required when a spec is revised after approval

Create `spec-changelog.md` in the feature folder at the first change after Helder approved the spec and implementation began. Separate file, never embedded in the spec.

```markdown
# Spec Changelog — [Feature Name]

| Date | Changed file | What changed | Why |
|------|-------------|--------------|-----|
```

- One row per spec revision, summarised.
- **Why is mandatory** and concrete ("found during testing", "Helder changed direction"), not "updated for clarity".
- The `amend:` commit prefix (CLAUDE.md § Amending These Rules) is the git record; this file is the readable summary.

## Functional vs technical separation

`requirements.md` holds what the user needs: goals, behaviour, acceptance criteria, user-facing validation, business invariants, out of scope, vocabulary. `design.md` holds how the system is built: signatures, layer responsibilities, EF Core configuration, navigation stack, ViewModel state. Never mix them.

## Architecture reversibility documentation

Rate every Key Decision: **Easily reversible** (no migration or interface change) · **Reversible with effort** (migration or interface update) · **Hard to reverse** (data migration and consumers change) · **Irreversible** (data loss or breaking change).

"Hard to reverse" and "Irreversible" are flagged under Key Decisions and approved by Helder before implementation. Subagents escalate; they never decide these alone.

## Spec format portability rule

Plain Markdown only. A Mermaid diagram also needs a prose description. No links to external tools or ticket placeholders. File paths start at the repository root.

## Before finalizing

- **Failure modes:** document what happens on failure for each acceptance criterion, integration point and state transition (including an invalid starting state).
- **Tacit knowledge:** write down what a developer working only from the spec would get wrong.
- **Over-specification guard:** outcomes, not implementations. `requirements.md` ≤ 2 pages, `design.md` ≤ 3; beyond that, split the feature.

## Demo statement requirement

Every `tasks.md` task touching user-facing behaviour has `Demo: [actor] can [observable action] and sees [observable result].` A subagent that cannot write it does not understand the task.

## Spec ownership constraint

**Specs are written by Helder (Architect), not by subagents.** Subagents implement them; they do not write, rewrite or significantly alter them.

- **Allowed:** read; log a gap (`blocked: spec gap`); flag ambiguity with options and a recommendation; add a change note on a discrepancy.
- **Not allowed:** create `requirements.md`/`design.md`; fill a gap or choose an interpretation alone; rewrite criteria to match the implementation.
- **Exception:** a `> **Spec updated [YYYY-MM-DD]:** one-line note`, only for a decision the main agent explicitly authorized.

## Decision log — fourth optional spec file

`decisions.md` beside the three spec files, for a long-lived feature with more than 3 Key Decisions or decisions spread over sessions. One dated entry each: Context, Decision, Consequences. Not for simple CRUD.

## Spec versioning discipline

Unshipped specs only. A shipped spec is immutable: the change goes in a `changes/YYYY-MM-DD-<slug>/` folder beside it.

When a spec is updated after implementation started:

1. Add at the top of the file: `> **Spec updated [YYYY-MM-DD]:** [what changed and why]`
2. Do not delete old content: `~~strikethrough~~` it and note what replaced it.
3. Update `tasks.md`: add new tasks, mark irrelevant ones `[CANCELLED: reason]`.
4. Set the task-log status to `Spec updated — re-planning required` before stopping.

## Spec-update gate — after implementation

Unshipped specs only; for a shipped spec, record the discrepancy in a `changes/` folder.

Before a task is marked `To Review`, ask "Does the spec still accurately describe what was built?" Any discrepancy, even minor:

1. Update `requirements.md` or `design.md` to what was built (within § Spec ownership constraint).
2. If it affects later tasks, set the task-log status `Spec updated — re-planning required`.
3. Never end a task or commit with a stale spec.

## Rebuild test — feature close-out spec quality check

A diagnostic, not a requirement. After all tasks are checked and final review passed, apply it to complex features (2+ layers or over 2 h), when implementation diverged significantly, when Helder suspects the spec is wrong, or as a periodic audit (e.g. quarterly for active features).

1. A fresh session gets only `requirements.md`, `design.md` and the test suite, and is asked "Implement this feature".
2. Count the places where its output contradicts the delivered implementation.

| Divergences | Action |
|-------------|--------|
| 0–1 | Close the feature |
| 2–3 | Update the spec before closing |
| 4+ | Revise the spec substantially; consider whether the implementation itself is correct |
