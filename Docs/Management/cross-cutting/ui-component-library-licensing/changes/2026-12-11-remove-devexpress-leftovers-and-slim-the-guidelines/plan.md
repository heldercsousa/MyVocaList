# Plan: remove DevExpress completely, slim the guidelines, tune the setup

## Context
`/doctor` plus your questions: should MCP servers replace the hand-kept MD3 and Syncfusion guidelines, where are cheaper and more accurate sources, and: **remove DevExpress completely, except where Syncfusion has not replaced it yet.**

No `.csproj`, `.props`, `.xaml` or `.cs` file mentions `DevExpress`, so nothing is waiting for a Syncfusion replacement. What remains is names, comments, config, hooks, rules and guideline files. Some of it is harmful: `constitutional-guard.py` and `CLAUDE.md` still point agents to DevExpress controls.

## Findings

**Verdict on your question:** do not delete the guidelines wholesale. Delete the DevExpress files, replace copied vendor and MD3 text with lookups, and keep project decisions (no outside source has them).

| Need | Source to use | Tested result |
|---|---|---|
| Syncfusion Toolkit API | Context7 `/syncfusion/maui-toolkit` | Good: property table, defaults, example |
| Syncfusion suite controls (Inputs, Buttons) | `sf-maui-mcp` | Fair to weak: noisy, partial; suite coverage in Context7 not verified |
| MD3 rules | Context7 `/websites/m3_material_io` | Good: verbatim quotes with URLs; floating-toolbar details missing. Playwright crawl only when this falls short |
| MAUI, EF Core, SQLite APIs | Context7, then Microsoft Learn | Learn samples are official but often SQL Server flavoured |
| Test and repository patterns | **Real repo files**, not samples | Current samples are wrong against the code |

**Health check**

| Check | Result |
|---|---|
| Install, version, skill and agent files, settings files | Healthy (2.1.345, latest). 3 old `claude.exe.old.*` copies, about 860 MB |
| Unused extensions | `devexpress-maui` MCP is now obsolete. Switched-off skills cost no context |
| Instruction files | Local files do not duplicate the project's. Always loaded: about 6.9k tokens (est.), already lean |
| Hooks (scripts run on events) | No timeouts. After-Bash hooks typically take 3.6 s |
| Auto mode, blocked commands | Already on by default; no new allow rules needed |

**Usage advice** (50 sessions and 523 subagent runs, 5 Nov to 11 Dec, all projects)
- 90%: sessions active over many hours. Start a fresh session per task.
- 32%: `Proame\.claude\rules\workflow.md` costs about 2k tokens per request. Trim it in that project.
- 24%: `implementor` model. Per run, haiku used about 1.85x the input tokens and 2.6x the output tokens of sonnet. Task mix was not controlled and I did not compare prices, so this does not show haiku costs more money.
- 12%: Playwright. Already off here; only Proame uses it.

## Actions

Register one change first: `backlog_gen.py register` under `Docs/Management/cross-cutting/ui-component-library-licensing/` (shipped, so `changes/<date>-remove-devexpress-leftovers/`). Move this file there as `plan.md` and register it in `MyVocaList.sln`.

### A. DevExpress out of tooling and rules (commit on `develop`)
1. **Salvage first** the project-only notes from `dx-*` files: style keys and the missing-key crash, BindableProperty patterns, birthday decision, blur rule, compiled-binding gotcha. They go into a new short `.claude/library/syncfusion-patterns.md` (decisions and gotchas only; API lookups point to Context7).
2. Delete `.claude/library/devexpress-patterns.md` and the 11 `dx-*.md` files (about 10k tokens est.).
3. Remove the `devexpress-maui` server from `.mcp.json` and `settings.local.json`; add `sf-maui-mcp` and the two Context7 IDs to `mcp-governance.md`.
4. Rewrite references: `CLAUDE.md` (stack, MCP list, the two "not yet migrated" parentheticals; `amend:` commit), `rules/constraints-registry.md`, `implementor.md`, `spec-reviewer.md`, `sln-build.md`, `sln-review.md`, `myvocalist-coding/SKILL.md`, `memory-bank/MEMORY.md`, and the other `library/*.md` files that mention DX (`git grep` list).
5. Hooks: `constitutional-guard.py` says `SfBottomSheet`; drop DevExpress entries in `process_checks.py` and `protect-generated.py` with their tests; delete `scripts/migration/check_dx.py`, its test and the matching `githooks/pre-commit` block.
6. `README.md` and `Docs/DevEnv/devenv-setup.md`: remove DevExpress stack, feed and license text.

New wording for the two constitutional lines (the rules do not get weaker):
- "NEVER `DisplayAlert` / `DisplayActionSheet` / `DisplayPromptAsync`; use `SfBottomSheet`."
- "Syncfusion first (the Toolkit, then the Community-License suite); stock MAUI only when Syncfusion has no equivalent. No DevExpress."

### B. DevExpress names in code (worktree, subagent, own task)
- Rename `AutocompleteDXFieldLogic.cs` and its test file to `AutocompleteFieldLogic`.
- Fix DX comments and the dead `<see cref="AutocompleteDXField"/>` in `AutocompleteField`, and comments in `CrudListView`, `ListItemLeadingMonogram`, `VenueMapPickerPage`.
- Keep `SheetState.cs` and `SheetStateConverter`: they are the project's own types and in use.
- These are shared components, so **approving this plan is the gate-4 approval**. No behaviour or visual change.

| Component | Consumers | Risk | Check |
|---|---|---|---|
| AutocompleteField | ArtistFormPage, PersonFormPage, SongFormPage | Rename breaks the build | Build and tests |
| CrudListView | Artists, People, Songs, Venues pages | Comment only | Build |
| ListItemLeadingMonogram | PeoplePage | Comment only | Build |

### C. Cheaper and more accurate guidance (commit on `develop`)
1. `testing-test-types.md` and `fscheck`: replace the wrong samples (old constructor, 30 vs 60 character limit, missing methods) with pointers to `VenueServiceTests.cs`, `VenueRepositoryTests.cs`, `TestDbContextFactory.cs`.
2. UI and global-using samples in `code-style-reference`, `crud-*`, `dialogs-validation`: replace with pointers to `VenuesPage`, `VenueFormPage`, `ObservableRangeCollection.cs`, `GlobalUsings.cs`.
3. `m3-*.md`: keep project choices, replace copied MD3 text with the Context7 ID.
4. Fix stale items: `database-indexing` (columns that do not exist), wrong test paths, `SearchAppBar` and form-button contradictions, dead `.claude/rules/` links, `implementor.md` routing to the superpowers TDD skill. Archive the old autocomplete MD3 guideline; check `search-picker-pattern` before archiving it.
5. Remove duplicated blocks in `implementor.md`, `orchestrator.md`, `workflow-rule-1`, `rules-6-7-8` (one copy plus a pointer).
- Expected saving in C: about 7k tokens (est.), mostly read on demand, more in implementor runs.

### D. Setup
1. `implementor` model: keep `haiku` as default, use `sonnet` for tasks over 2 files, and make `orchestrator.md` say the same (today it contradicts the file header).
2. `.claude/settings.json`: `plansDirectory` to `.claude/plans`, so plan files stop landing in `Docs/Management`.
3. Delete `~/.local/bin/claude.exe.old.*`.

**Not changing:** shipped specs and history in `Docs/` (immutable), the exception log, switched-off skills, user plugins, permissions.

## E. Guidance loading and agent settings (approved 2026-12-11)

### Evidence
- Past 400 subagent runs here (248 `implementor`): on-demand guidelines are rarely opened. By Read or `cat`: `code-style-reference` 2 of 248, `testing-reference` and the `crud-*` files not in the top 14, `maui-current-apis` 20 of 248. Grep and rules pasted into briefings were not counted.
- Custom subagents already receive `CLAUDE.md` and `.claude/rules/`, yet `implementor.md` tells them to read three of those files and to invoke a skill that is already preloaded.
- User settings give haiku an auto-compact window of 1,000,000 tokens.
- Docs read 2026-12-11 (memory, sub-agents, skills, hooks). Skills and `SubagentStart` details came from page summaries.

### Guidance patterns compared with ours

| Pattern | Advantage | Drawback | Verdict |
|---|---|---|---|
| `agent.md` | none | Claude Code does not read it | No |
| `AGENTS.md` | shared with other tools | ignored by default when `CLAUDE.md` exists | No |
| Folder `CLAUDE.md` (e.g. `Tests/`) | loads only when a file there is used; sits beside the code | one folder each; scattered | No |
| `.claude/rules/*.md` with `paths:` | same on-demand loading, one place, one rule covers many folders, delivered without the agent choosing to read | triggers on Read/Write/Edit/`cat`, not on Grep | **Yes** |
| Skill `paths:` | limits when a skill is offered | the model still has to choose it | No |
| `@imports` | tidier files | saves no context | No |
| `omitClaudeMd` | smaller agent start | reviewers and implementor would lose the constitutional rules | No |
| `SubagentStart` hook | injects text per agent type | the agent file already does that | No |
| `context: fork` on `/sln-review` | review output stays out of the main context | the forked agent cannot see the conversation | Trial |

### E1. Path-scoped rules (each under about 1k characters: gotchas and pointers only)

| File | `paths` | Content |
|---|---|---|
| `rules/path-tests.md` | `**/Tests/**` | real SQLite, no mocked DbContext, AC comment, reference test files |
| `rules/path-ui.md` | `**/*.xaml`, `**/MyVocaList/UI/**` | `SafeAreaEdges`, `SfBottomSheet`, one XAML file at a time, `crud-*` pointers, invoke `maui-current-apis` |
| `rules/path-viewmodels.md` | `**/*ViewModel*.cs` | loading pattern, `CrudListViewModelBase`, no `Shell.Current` |
| `rules/path-infra.md` | `**/Infra/**` | collation rule, migrations are sequential-only, `database-indexing` pointer |

`testing.md` stays always loaded: TDD order matters before any test file is opened.
First step is a one-rule trial: an implementor in a worktree reads a test file and must report the rule text. This confirms the patterns match inside `.claude/worktrees/`. If it fails, stop and report.

### E2. Agent settings

| Agent | Change | Reason |
|---|---|---|
| implementor | `autoCompactWindow: 150000` | caps context growth on long runs; the Checkpoint block covers what compaction drops |
| implementor | delete "read `CLAUDE.md`/`workflow.md`/`code-principles.md`" and "invoke `myvocalist-coding`" | already delivered |
| verifier, spec-reviewer, plan-reviewer | `effort: medium` | they are the quality gates; today they inherit the session effort |

Not proposed: `isolation: worktree` (branches from the default branch, we need `develop`), `memory:` (unreviewed context, against the authorship rule), `maxTurns` (no run-length distribution measured), per-agent `mcpServers` (unused tool schemas are already deferred), a separate tester agent (E1 gives any agent the test guidance).

## Verification
- `git grep -i -E "devexpress|\bdx[:-]|DXField" -- . ":!Docs" ":!.claude/exception-registry.md"` returns only unrelated minified Leaflet files.
- Build with 0 errors; all tests pass; hook script tests pass; `claude plugin validate .claude/skills` passes.
- Every path named in an edited guideline exists.
- `/mcp` no longer lists `devexpress-maui`.

## Warnings
- The `sqlite` MCP failed to connect this session.
- A DevExpress NuGet feed or license file may remain on your machine, outside the repo. I have not checked; remove it yourself if you no longer want it.
- The memory note "MD3 claims need verbatim crawl" stays as is unless you accept Context7 quotes as enough.
- You review the rule and `CLAUDE.md` diffs before they are committed.

## F. SDD guidance (PROPOSED, not yet approved)

### Evidence
- `DevCycleCraft/sdd/`: about 2 MB (about 500k tokens, est.). Never auto-loaded. Of 466 transcripts since 2026-11-05, 2 opened anything in it.
- `CLAUDE.md` ranks that folder first when guidance conflicts; `project-governance-reference.md` calls it "reference material only".
- `spec-writing-guide.md` (about 5k tokens, est.) is the operative guide; 6 of the 466 transcripts opened it.
- GitHub Spec Kit (Context7 `/github/spec-kit`) has a spec template with user stories, acceptance scenarios, requirements and success criteria. That template has none of our item frontmatter, design sections or spec ownership, and it uses a different file set.

### Verdict
| Material | Action | Reason |
|---|---|---|
| `sdd/` folder | keep as history, do not replace | it costs nothing until opened; Context7 would add calls, not save tokens |
| `CLAUDE.md` priority line | rank `spec-writing-guide.md` and `workflow.md` instead of `sdd/` | an agent settling a conflict must not need 500k tokens of research |
| `spec-writing-guide.md` | keep; condense the generic advice (portability, tacit knowledge, over-specification, failure modes, reversibility, decision log) to a line each | about 1.3k tokens (est.) saved per read |
| `spec-writing-guide.md` versioning sections | say they apply to unshipped specs only | today they read as in-place edits of shipped specs, which `CLAUDE.md` forbids |
| `spec-writing-guide.md` rebuild test | replace "spec size calibration table" with "2+ layers or over 2 h" | the named table does not exist |
| Spec Kit | do not adopt | migration estimated at 1 to 2 weeks in `Docs/Design/tooling-evaluations.md` |
