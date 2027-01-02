# Mutation Testing with Stryker.NET — Reference

> Extracted from `.claude/rules/testing.md` (2026-07-05, rules-file-refactoring Task 09–10). Its own on-demand file because mutation testing is a periodic quality gate, not per-commit work — no reason to carry it in the unconditionally-loaded rule. Discovered via the `myvocalist-coding` skill map or the `testing.md` routing table.
> Content moved verbatim; corrupted code fences normalized only.

Use mutation testing to detect tests that pass even when the production code is subtly wrong. Stryker.NET introduces small code mutations and verifies that at least one test fails per mutation.

## When to run

- After completing a Level A feature (see `testing.md` TDD Level Guidance)
- When a bug is found in production in an area believed to be well-tested
- As part of a quality audit requested by Helder

> Do NOT run Stryker on every commit — it is slow (minutes to hours). Run it as a periodic quality gate, not a CI gate.

## Setup

Pinned as a local tool in `dotnet-tools.json`: run `dotnet tool restore` once per checkout.

## Running

```bash
# From Tests/. --project takes a file name, not a path.
dotnet stryker --project MyVocaList.Services.csproj --mutate "**/SongResolutionService.cs" \
               --reporter json --reporter html --output <folder outside the repo>
```

- Works for `Services`. The MAUI project cannot be analysed, so view models are checked with branch coverage instead (`dotnet test --collect:"XPlat Code Coverage"`).
- Start-up takes about 10 minutes, even for one file. Use a quiet machine: other builds cause timeouts and retries.
- **Finding useless tests:** add `--disable-bail`. The report then lists every test that catches each planted bug; a test that catches none is a candidate for removal. It is slower.
- **Checking a test cut:** run the same files before and after. A planted bug caught before and missed after means a test must come back.

## Interpreting results

| Outcome | Meaning | Action |
|---------|---------|--------|
| **Killed** | A test caught this mutation | Good |
| **Survived** | No test failed for this mutation | Possible test gap — decide in the triage below |
| **No coverage** | No test exercises this code at all | Test gap or Level C code — classify and decide |
| **Timeout** | Mutation caused an infinite loop | May indicate a logic bug in the code |

## Target mutation score

| Layer | Minimum score |
|-------|--------------|
| Services (Level A methods) | 80% |
| Repositories (Level B methods) | 60% |
| ViewModels (Level A state transitions) | 70% |

> Guides, not goals. Do not add tests only to raise the score.

## Surviving mutant triage

For each surviving mutant, decide:
1. **Extend or write a test** — only when a user would notice the bug (`testing.md § Keep the suite small`)
2. **Exclude the mutant** — the mutation is semantically equivalent (e.g., `i++` vs `i += 1`); add to `.stryker-config.json` excludes with a comment explaining why
3. **Reclassify code as Level C** — if the surviving mutant is in trivial plumbing, record the decision in the task-log

## Configuration file

Create `.stryker-config.json` at solution root when exclusions are needed:

```json
{
  "stryker-config": {
    "mutate": [
      "**/*.cs",
      "!**/GlobalUsings.cs"
    ],
    "excluded-mutations": ["StringLiteral"]
  }
}
```

---

> **Authorship note:** This file must be human-reviewed before it is relied upon (CLAUDE.md § Continuous Enhancement — Authorship).
