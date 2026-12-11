# Spec-Writing Guide — MyVocaList

> Loaded on-demand. Reference when writing `requirements.md`, `design.md`, or `tasks.md`.
> For the spec decision table (when to write a spec at all), see `.claude/rules/workflow.md § Rule 1`.

---

## Spec language — determinism

In spec files (`requirements.md`, `design.md`) and in task descriptions, vague quality adjectives are **prohibited**. They force agents to invent their own thresholds, producing code that is technically compliant but misaligned with intent.

**Prohibited terms:** fast, slow, quick, responsive, robust, secure, user-friendly, intuitive, handles gracefully, works correctly, performs well, reasonable, appropriate, suitable, adequate.

**Replace with measurable thresholds:**

| Instead of | Write |
|------------|-------|
| "the list loads quickly" | "the list renders within 300 ms on a mid-range Android device" |
| "handles errors gracefully" | "returns `(false, "message")` on failure; no exception escapes the service boundary" |
| "the form validates correctly" | "name ≤ 30 chars; empty name returns `(false, "Name is required")`" |
| "secure storage" | "stored via `SecureStorage.SetAsync`; never in `Preferences` or plain SQLite" |

If the threshold is not yet known, write: `[threshold TBD — establish before implementation starts]`. This is valid in a draft spec; it is **not** valid when a task is dispatched to a subagent.

**Rule:** Any acceptance criterion containing a prohibited term is not ready for implementation. The Tester cannot write a deterministic test from it; the Builder cannot implement it without guessing.

---

## Acceptance criteria format

All acceptance criteria in `requirements.md` must use one of these two formats:

**Given/When/Then (for behavior-driven scenarios):**
```
Given [precondition]
When [action]
Then [expected outcome]
And [additional outcome if needed]
```

**EARS (Easy Approach to Requirements Syntax — for system-level rules):**
```
WHEN [trigger], the system SHALL [response]
WHILE [state], the system SHALL [behavior]
IF [condition], THEN the system SHALL [action]
The system SHALL [always-on constraint]
```

Use Given/When/Then for user-facing flows. Use EARS for background rules, constraints, and invariants.

**Never write vague acceptance criteria** such as "the system should work correctly" or "users can manage X." Every criterion must be falsifiable — a test must be writable from it.

---

## requirements.md — mandatory sections

- **User stories** — "As a [role], I want [action] so that [value]"
- **Acceptance criteria** — one per user story (see Given/When/Then format above)
- **Validation rules** — field constraints, business invariants
- **Out of Scope** — explicit list of what this feature does NOT do; prevents scope creep during implementation
- **Domain Vocabulary** — define every domain term used in the spec (e.g. "Round", "Queue Entry", "Absence"). All stakeholders and agents must use these exact terms — no synonyms.

---

## design.md — mandatory sections

- **Architecture** — which layers are affected, how they interact
- **Interfaces** — new or modified service/repository interfaces with signatures
- **Page structure** — screens, navigation flows
- **Interaction flows** — sequence of user actions and system responses
- **Invariants & Postconditions** — system invariants that must hold after every operation (e.g. "Queue always has at least one active singer", "Round number is monotonically increasing")
- **Key Decisions** — one entry per significant design choice, using this format:

  ```
  ### Decision: [short title]
  **Chosen approach:** [what was decided]
  **Alternatives considered:** [what was rejected and why]
  **Reversibility:** [Easily reversible | Reversible with effort | Hard to reverse | Irreversible]
  **Rationale:** [why this approach was chosen]
  ```

### design.md — optional but recommended sections (for complex features)

- **State machine** — if the feature introduces entity state transitions, document the full state diagram: states, transitions, triggering events, guards. Example: `QueueEntry` states: `Waiting → Singing → Done | Absent`. Without this, subagents invent their own state models.

---

## Item folder file set + frontmatter

Every registered item (feature, activity, change, Critical/Major bug) is a folder whose `README.md`
begins with a flat `key: value` frontmatter block. `register` writes it; agents edit values, never
the rendered row.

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

Parsing is stdlib-only and deliberately restricted (NFR-1): flat `key: value`, no lists, no nested
blocks, no anchors. Anything nested is a validation error naming the key.

`goal`/`gate` are the row's Notes and are **mechanically bounded**: ≤ 3 sentences, ≤ ~50 words,
exactly one backticked path, and no commit hashes, review verdicts, `AC-N`, `N/M green`, token
counts, or extra file paths. Everything that does not fit goes in the `README.md` body below the
frontmatter, which has no limit. The bound is enforced by `validate()` — a violation aborts
regeneration and names the folder; it is not a style suggestion.

---

## spec-changelog.md — required when a spec is revised after approval

Create `Docs/Management/[section-or-filing-dir]/[feature]/spec-changelog.md` the first time an approved spec is modified. Every subsequent revision adds a row.

### Format

```markdown
# Spec Changelog — [Feature Name]

| Date | Changed file | What changed | Why |
|------|-------------|--------------|-----|
| 2026-05-18 | requirements.md | Added AC for empty queue edge case (AC-07) | Found during testing: app crashes on empty queue |
| 2026-05-20 | design.md | Updated ISingerService.GetPagedAsync signature — added `includeAbsent` param | Discovered during Wave 3: absence filter needed at repo level |
```

### Rules

- **One row per spec revision** — not one row per changed line. Summarize the change.
- **Why column is mandatory** — "found during testing", "bug discovered in production", "Helder changed direction" — not "updated for clarity".
- The `amend:` commit prefix (CLAUDE.md § Amending These Rules) provides the git-level record; `spec-changelog.md` provides the human-readable summary.
- `spec-changelog.md` is a separate file — never embed it inside `requirements.md` or `design.md`.
- Not required for pre-approval changes — only after Helder has approved and implementation has begun.
- **Integration contracts** — if the feature calls external systems (APIs, MCPs, platform services), document the request/response contracts, error modes, and retry behavior. Never leave integration assumptions implicit.

---

## Functional vs technical separation

`requirements.md` and `design.md` serve different audiences and must not be mixed.

| Belongs in `requirements.md` | Belongs in `design.md` |
|------------------------------|------------------------|
| User goals and intent | Interface signatures |
| What the system must do | How the system does it |
| Acceptance criteria (Given/When/Then) | Layer responsibilities |
| Validation rules from user perspective | EF Core entity configuration |
| Business invariants | Navigation stack design |
| Out of scope statements | Repository method signatures |
| Domain vocabulary | ViewModel state machine |

**Rule:** If you cannot decide which file a piece of information belongs in, ask: "Is this about what the user needs, or how the system is built?" User need → `requirements.md`. System construction → `design.md`.

---

## Architecture reversibility documentation

Rate every Key Decision: **Easily reversible** (no migration, no interface change) · **Reversible with effort** (migration or interface update) · **Hard to reverse** (data migration and consumers change) · **Irreversible** (data loss or breaking change).

**Rule:** "Hard to reverse" and "Irreversible" decisions are flagged under Key Decisions in `design.md` and approved by Helder before implementation. Subagents escalate; they never decide these alone.

---

## Spec format portability rule

Plain Markdown only. A Mermaid diagram also needs a prose description. No links to external tools or ticket placeholders. File paths start at the repository root.

---

## Failure-mode analysis

Before finalizing, document what happens on failure for each acceptance criterion, each integration point and each state transition (including an invalid starting state).

---

## Demo statement requirement

Every task in `tasks.md` that touches user-facing behavior must include a **demo statement**: a one-sentence description of what a human observer would see when the task is complete.

Format: `Demo: [actor] can [observable action] and sees [observable result].`

Examples:
- `Demo: Admin taps "Add Singer" and sees the new singer appear at the bottom of the queue list immediately.`
- `Demo: The queue page loads within 500ms with all singers in their correct round-based order.`
- `Demo: Tapping an absent singer shows a bottom sheet with "Mark as Returned" and "Remove" options.`

**Purpose:** Demo statements prevent tasks from being marked "done" when the code compiles but the feature doesn't work as intended. A subagent that cannot write a demo statement does not understand the task.

---

## Spec ownership constraint

**Specs are written by Helder (Architect) — not by subagents.**

Subagents implement what the spec says. They do not write, rewrite, or significantly alter specs.

| Allowed for subagents | Not allowed for subagents |
|-----------------------|--------------------------|
| Read the spec | Create `requirements.md` or `design.md` from scratch |
| Note a spec gap in the task-log (status: `blocked: spec gap`) | Fill in the spec gap unilaterally |
| Add a change note to a spec when implementation reveals a discrepancy | Rewrite acceptance criteria to match their implementation |
| Flag an ambiguous requirement with options + recommendation | Choose between ambiguous interpretations without escalating |

**Why:** Specs written by subagents reflect what the subagent found convenient to implement, not what the user actually needs. The spec is Helder's voice — it must come from Helder.

**Exception:** A subagent may add a `> **Spec updated [YYYY-MM-DD]:** one-line note` to an existing spec file when updating it per the spec versioning discipline — but only to reflect a decision that was explicitly authorized by the main agent.

---

## Tacit knowledge capture

Before finalizing, ask what a developer working only from the spec would get wrong (unstated assumptions, edge cases, dependencies) and write the answers into it.

---

## Over-specification guard

Thin spec: specify outcomes, not implementations. `requirements.md` ≤ 2 pages, `design.md` ≤ 3 pages; beyond that, split the feature.

---

## Decision log — fourth optional spec file

Optional `decisions.md` beside the three spec files, for a long-lived feature with more than 3 Key Decisions or decisions spread over sessions. One dated entry each: Context, Decision, Consequences. Not for simple CRUD.

---

## Spec versioning discipline

Unshipped specs only. A shipped spec is immutable: the change goes in a `changes/YYYY-MM-DD-<slug>/` folder beside it.

When a spec is updated after implementation has started:

1. **Add a change note at the top of the updated file** using this format:
   ```
   > **Spec updated [YYYY-MM-DD]:** [one sentence describing what changed and why]
   ```
2. **Do not delete old content** — mark superseded sections with `~~strikethrough~~` and add a note explaining what replaced them.
3. **Update `tasks.md`** to reflect the change: add new tasks, mark any tasks that are now irrelevant as `[CANCELLED: reason]`.
4. **Notify the main agent** by setting the task-log status to `Spec updated — re-planning required` before stopping.

Rationale: Versioned specs allow the main agent to understand what changed mid-flight and assess the impact on in-progress or pending tasks.

---

## Spec-update gate — after implementation

Unshipped specs only; for a shipped spec, record the discrepancy in a `changes/YYYY-MM-DD-<slug>/` folder.

When a subagent's work reveals a discrepancy between the spec and the delivered code (even a "minor" one), the following must happen before the task is marked `To Review`:

1. Update `requirements.md` or `design.md` to reflect what was actually built.
2. Note the change in the task-log as `Spec updated — re-planning required` if it affects subsequent tasks.
3. Never leave the spec stale at the end of a task. A stale spec is technical debt that compounds with every subsequent wave.

> **Staleness prevention:** Every implementation task must end with a brief spec-review question: "Does the spec still accurately describe what was built?" If the answer is no, fix the spec before committing.

---

## Rebuild test — feature close-out spec quality check

When a feature is considered complete (all tasks checked in `tasks.md`, final review passed), perform the **rebuild test** as a spec quality diagnostic before closing the feature.

**Rebuild test protocol:**
1. Take the completed feature's spec (`requirements.md` + `design.md`) and the test suite — without the existing implementation
2. In a fresh Claude session (empty context), provide only the spec and the test suite and ask: "Implement this feature"
3. Compare the generated output against the actual implementation
4. Count the number of places where the generated output contradicts the delivered implementation

**Interpretation:**
| Divergences | Meaning | Action |
|-------------|---------|--------|
| 0–1 | Spec accurately describes the implementation | Close the feature |
| 2–3 | Spec has minor gaps or imprecisions | Update the spec before closing |
| 4+ | Spec has significant gaps — a new developer would implement it differently | Revise the spec substantially; consider whether the implementation itself is correct |

**This is a diagnostic, not a requirement.** Apply it:
- For complex features (2+ layers or over 2 h)
- When the implementation diverged significantly from the original spec
- When Helder suspects the spec does not reflect the delivered behavior
- As a periodic quality audit (e.g., once per quarter for active features)

**What the rebuild test reveals:**
- Missing acceptance criteria (the generator produces different behavior because there was no criterion forbidding it)
- Over-constrained specs (the generator ignores constraints that are too detailed to be meaningful)
- Tacit knowledge gaps (the generator makes a "reasonable" choice that contradicts the actual behavior because the constraint was never written)
