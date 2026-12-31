---
id: g4-sdd-guidelines-without-the-theory
title: G4 SDD guidelines without the theory
status: ✅ Done
target: 2026-12-30
section: DevCycleCraft
parent: guidelines-live-sources
goal: Cut generic theory and repetition from the spec guides and keep our own process.
gate: waits for G6
closed: 2026-12
kind: change
---

# G4 SDD guidelines without the theory

Rule, source table and findings: `Docs/Management/DevCycleCraft/guidelines-live-sources/README.md`.

**Owns:** `.claude/library/spec-writing-guide.md`, `.claude/library/workflow-rule-1.md`
**After:** G6

## Scope

Label every section of the owned files *keep*, *living example*, *source link* or *delete*, apply it, and record the
table here for Helder to review. Keep the `##` headings that other files link to, or fix those links.
Never delete a project decision, a known trap or a Helder ruling.

## Done when

Every rule used by the reviewers, hooks and commands still exists.

## Result (2026-12-30): sections that were not simply kept

| File § Section | Label | Why |
|---|---|---|
| guide § Functional vs technical | delete | Reduced to three sentences |
| guide § Demo statement, ownership, rebuild test | keep | Motivation cut; rules and thresholds kept |
| guide § Failure modes, tacit knowledge, over-specification | keep | Merged under "Before finalizing" |
| guide § spec-changelog | keep | Sample rows removed |
| rule 1 § Two decision tables | keep | Merged into one |
| rule 1 § Spec as source of truth, structure, thresholds | delete | Repeated `CLAUDE.md` and `workflow.md` |
| rule 1 § ROI J-curve, blast radius | delete | Theory |

Sizes: `spec-writing-guide.md` 16,248 → 9,674; `workflow-rule-1.md` 12,472 → 7,595 bytes.

## For Helder

`spec-reviewer.md` demands "7 SDD elements" that our guide never lists, and checks `Docs/specs/`, which is not where specs live. A spec that follows the guide could fail that review.
