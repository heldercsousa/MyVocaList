# Testing Rules — Routing Table

> Full detail (structure, patterns, naming, Tester/Builder split, running tests, quality-audit) lives in `.claude/library/testing-reference.md`; periodic techniques in `library/mutation-testing-stryker.md` and `library/property-based-testing-fscheck.md`. The project-core never-miss rules stay inline. TDD applies to all new/modified Services, ViewModels, Repositories. Generic xUnit/Moq/ViewModel setup: `maui-unit-testing` skill. (`superpowers:test-driven-development` is deliberately NOT enabled — see the authority note below.)

## TDD within SDD (never-miss)

Every acceptance criterion is covered by a test; one test may cover several. Do not write a test with no AC (add the AC to the spec first). Level A and B code needs a test (table below). Red → run (confirm it fails for the right reason) → Green (minimal code) → Refactor; one test at a time in a single-agent session.

## Acceptance Criteria Traceability (never-miss — project SDD core)

Every test covering user-facing behavior traces to an AC in `requirements.md`.
- **Format:** first line of the test's doc/inline comment: `// [AC] REQ-VENUE-03: <criterion>`; several ACs: `// [AC] REQ-VENUE-03, -04: <behaviour>`.
- **Rules:** every AC is covered by a test; never split a test only to have one per AC; AC IDs come from the spec (don't invent); infra tests (`TestDbContextFactory`, builders) are exempt.
- **Traceability matrix** (AC ID | Criterion | Implementation location | Test method) goes in the task-log at code review (template: `workflow.md` Rule 5). Missing rows = missing tests = incomplete feature.

## Keep the suite small (never-miss `[HARD RULE]`)

Before writing a test, ask: **which bug would this catch that no other test catches?** No answer, no test.

- **Extend before adding.** Search for a test of the same behaviour and extend it. No new test file per feature, bug or field.
- **Inputs of one rule are rows of one `[Theory]`**, not separate tests.
- **Prove each rule once**, at the cheapest layer that runs the real code. Do not prove it again in the layers above.
- **Check results, not calls.** Use `Verify` only when the call is the outcome, e.g. no network request when offline.
- **A rule shared by several services or forms gets one test**, not one per service or form.
- **No tests for** constants, records, getters, default values, registrations, test helpers, source text or code nobody calls. Exceptions: `Tests/Architecture/`, and a registration that caused a bug.
- **Removing a feature or provider removes its tests** in the same commit.

## TDD Level Guidance by Risk (never-miss — project calibration)

| Level | Risk | Test requirement |
|-------|------|------------------|
| **A** | High — business logic, validation, state mutation, user-facing failure | Full TDD (Red→Green→Refactor); each rule a user would notice, plus its failure path. Property-based only for a true invariant |
| **B** | Medium — query logic, mapping, pagination, EF config | Example tests for happy path + key edges; integration tests for queries |
| **C** | Low — pure plumbing, DI registration, DTO records, trivial getters | No mandatory test; document the no-test decision in the task-log if the task has ACs |

Escalation: a Level-C method that later causes a production bug is reclassified A/B with a regression test before fixing.

> **Authority note (project rule governs):** this risk-tiered model is intentional and OVERRIDES the absolutist "no production code without a failing test, no exceptions" stance of the generic `superpowers:test-driven-development` skill. Level C = no mandatory test is correct for this project.

### Regression tests

When fixing a bug, write the failing test FIRST, confirm it fails, then fix, then confirm it passes. If a test of that behaviour exists, extend it instead of adding one. (Severity → when mandatory: `bug-tracking.md`.)

## Builder Must Not Modify Tests (never-miss — HARD discipline)

During Green, the Builder edits **production code only**. Never edit a test to pass, comment out an assertion, weaken setup, or delete a test that won't pass. A test is an encoded AC — changing it without changing the spec is silent spec deletion. If a test appears wrong: stop, log `blocked: spec gap`, escalate to Helder. Do not self-adjudicate. Removing or merging tests is its own task, from a list Helder approved; it is never part of making a test pass.

## Project anti-patterns (never-miss)

- **Repository tests use real SQLite** (temp file), never the in-memory EF provider — it doesn't replicate SQLite collation quirks (`EF.Functions.Collate`).
- **Never mock the DbContext** in repository tests — EF query translation only runs against a real provider.
- **Service tests use Moq** (no real DB); **never call `Shell.Current`** in ViewModel tests (null in test context — wrap navigation behind an interface).

## Routing

| Need | Source |
|------|--------|
| Structure, test-type patterns, naming, what-to-test, Tester/Builder split, running tests, quality-audit | `.claude/library/testing-reference.md` (family index — read ONLY the section file needed) |
