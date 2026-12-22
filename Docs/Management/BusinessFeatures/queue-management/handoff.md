# Session Handoff — Queue Management — 2026-12-22

Written by session "queue" after several context compactions, so that a fresh session can resume.

## Last completed wave
T-061..T-064 are all committed, merged into `develop`, pushed, and ticked `[x]` in `tasks.md`.
- T-061..T-063 are the Rebuild Test #2 fixes.
- T-064 fixes the layout problems found in the S23 device check.

Every task in `tasks.md` is now `[x]`.

## Current state
- Branch: `develop` at `ebbb8df2`, pushed. The working tree is clean, except for the untracked `.claude/plans/`, which is intentional; leave it alone.
- No queue worktree is open. The 13 older worktrees under `.claude/worktrees/` are left for Helder (decision 4).
- Build: Android Debug has 0 errors. The SDK is pinned by `global.json` (10.0.116, latestFeature), because SDK 11.0.100 breaks the compile.
  - Command: `dotnet build MyVocaList/MyVocaList.csproj -f net10.0-android`
- Tests: 2,790 passed and 0 failed.
  - Command: `dotnet test Tests/MyVocaList.Tests.csproj`
  - Never build the .sln.
  - One pre-commit run failed once and passed on retry; the flaky test is not identified.
- Device: Galaxy S23 Ultra over USB (`adb -d`). It runs debug 0.3.0-alpha.0.354, which includes T-064.
  - Test data on the phone, safe to delete: event "QA_Event", singers QA Ana and QA Cy.
  - Emulator `queue_4gb_api36` is closed. Close it whenever it is not needed.
- Backlog item `queue-management` is 🟡 In Progress. ✅ waits for Helder (decision 1).

## Where the detail is
| Need | File |
|------|------|
| Task list and status | `tasks.md` (Phase 5 holds T-060..T-064) |
| Evidence, AC traceability, device results | `task-log.md` § 8 (Rebuild Test #2, T-061..T-063), "Device checks on the S23", "T-064" |
| Device session log | `Docs/DevEnv/device-debug-log.md`, 2026-12-22 entry |
| Spec | `requirements.md`, `design.md`, `spec-changelog.md` |
| Rebuild Test #2 divergences A–M | `task-log.md` § 8 |
| Closing procedure | `.claude/library/spec-writing-guide.md` § rebuild test; `workflow.md` Rule 3 (session-end reconcile) |
| Governed-component procedure | `.claude/rules/component-change-governance.md`, `.claude/library/component-safety-gate.md` |

## Decisions pending with Helder
1. **Mark queue-management ✅ Done?** Recommended yes. Every task is `[x]`, and device checks pass apart from the toolbar overflow button (2).
   - If yes: `python .claude/scripts/backlog/backlog_gen.py status queue-management "✅"`, then rotate `task-log.md` (527 lines, cap 300) with `tasklog_rotate.py`, update `README.md` (project root) for shipped state, and commit.
2. **Toolbar "More options" button is 40×48 dp, below REQ-QUEUE-44's 48 dp.** It is the platform toolbar's own overflow button, filled through `ToolbarItems` with `Secondary` order in `QueueLivePage.xaml.cs`. A fix needs the app-wide toolbar style or `SmallAppBar`, which is a governed change: its own task, a consumer map, a risk table and Helder's approval. Alternatively, accept it as a platform limitation.
3. **AutocompleteField governed change.** The venue field's 24 dp icons and the suggestion row height are under 48 dp. The change is registered under autocomplete-component and is still awaiting approval.
4. **13 older worktrees** under `.claude/worktrees/`: keep them or delete them.
5. **Divergence J:** the Add offer shows only when the search has no matches at all, so typing "Ana" when "Ana Souza" exists offers no Add. It is accepted as a limitation, because an exact match would need C#-side normalization, which the constraints registry forbids. Confirm, or ask for a spec change.

## Minor open items (no decision needed unless Helder wants them)
- The Done/Absent expander chevron is 40 dp wide inside a 48 dp header. Assumed fine because the header row is the tap target; not confirmed.
- First Queue open blocks the main thread for about 2.6 s, with no ANR. Helder accepted about 4 s earlier.
- `ReturnCommand` on the performance view is bound by no XAML, only by a test.
- The FAB uses the play icon for every label.
- The test tag EntryCount → REQ-QUEUE-04d is a weak fit.
- GlobalExceptionHandler crash policy is unreviewed.
- The intermittent pre-commit test failure is unidentified.
- uiautomator can't dump while a stage timer ticks. For swipe tests, start inside the row, never at the right edge, which triggers the back gesture.

## Contracts in play
None open. No interface is being consumed by an in-flight task.

## Files modified this session
- `global.json`
- `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml`
- `Services/QueueService.Promotion.cs`
- `QueueLiveViewModel.cs`, plus the `.EndEvent`, `.ReadyCheck` and `.UpNext` partials
- `QueuePerformanceViewModel.cs`
- `AddSingerSheetViewModel`
- Queue test files
- `tasks.md`, `task-log.md`, `requirements.md`, `design.md`, `spec-changelog.md`
- `Docs/DevEnv/device-debug-log.md`
- This file
