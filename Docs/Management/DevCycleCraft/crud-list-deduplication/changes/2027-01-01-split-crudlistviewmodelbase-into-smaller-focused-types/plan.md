# CRUD List Split Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:subagent-driven-development. Task status lives in
> [tasks.md](tasks.md), not here.

**Goal:** Split `CrudListViewModelBase` and `CrudListView` into types with one job each, with no change for the user.

**Architecture:** Internal collaborators behind the same public surface. The base and the view implement one narrow internal
interface per collaborator and forward to it.

**Tech stack:** versions come from the `.csproj` files. .NET MAUI, CommunityToolkit.Mvvm, Syncfusion MAUI, xUnit, Moq.

**Spec:** [requirements.md](requirements.md) and [design.md](design.md). Read both before any task. The interfaces and class
signatures are in `design.md § Interfaces`; use them verbatim.

## Global constraints

- Work only in the worktree `.claude/worktrees/crud-list-split`, branch `task/crud-list-split`. Every path is the worktree's
  copy. Specs, `tasks.md` and the task log are edited on `develop` by the orchestrator only.
- Existing tests are not edited. If one fails, the production code is wrong; if it looks wrong itself, stop and report.
- Add only the tests named here. Each new test is seen to fail once by breaking the line it protects, then the line is restored.
  The task report names the line and the failure message.
- Public and protected members stay the same, except `OnAfterLoad` (REQ-CLSP-04). Derived ViewModels and pages are not edited.
- No `partial` split to reduce size (REQ-CLSP-03).
- Collaborators never read `Items` or `SelectedItems` in a constructor (`design.md § Known traps`).
- Keep the comments that name BUG-089, REQ-DLH-01, REQ-DLH-05 and SQLITE-WORKAROUND with the code they explain.
- Invoke `myvocalist-coding` and `modern-csharp-coding-standards` first; `maui-current-apis` too for tasks 8 to 11.
- New tests start with `// [AC] REQ-CLSP-NN: <criterion>`. Test-only fakes are private nested classes.
- Edit one XAML file, build, then the next.
- **Devices:** Helder's S23 is in use by another session. Every `adb` command carries `-s emulator-<port>`. Never run
  `adb kill-server`, `adb start-server` or `adb -d`, and never `dotnet build -t:Run`, which may pick the phone.

**Commands** (from the worktree root)

| Name | Command |
|---|---|
| One class | `dotnet test Tests/MyVocaList.Tests.csproj --filter "FullyQualifiedName~<ClassName>"` |
| Full suite | `dotnet build Tests/MyVocaList.Tests.csproj`, then these three at the same time, each with `dotnet test Tests/MyVocaList.Tests.csproj --no-build --filter`: `"FullyQualifiedName~Unit.ViewModels"` · `"FullyQualifiedName~Integration"` · `"FullyQualifiedName!~Unit.ViewModels&FullyQualifiedName!~Integration"`. The three totals must add up to the total of `dotnet test --no-build --list-tests` |
| Android | `dotnet build MyVocaList/MyVocaList.csproj -f net10.0-android` |

If a part fails only when run beside the others, run that part alone before judging it, and report it.

## Review focus

1. Search text of only spaces: fetched as no query, not as spaces. (Task 1)
2. Confirm tapped twice: the delete runs once. (Task 1)
3. Load-more fails, then the user scrolls again: the same page is fetched again. (Task 1)
4. Select all, then more rows load: "select all" selects the new rows too, instead of clearing. (Task 1)
5. A key is typed while an older load is still fetching: the older rows do not appear. (Task 1)

## File structure

| File | Task |
|---|---|
| `MyVocaList/UI/ViewModels/CrudListViewModelBase.cs` | 1 to 6 |
| `Tests/Unit/ViewModels/CrudListBehaviourTests.cs` | 1 |
| `MyVocaList/UI/Pages/Base/CrudListPageBase.cs` | 1 |
| `MyVocaList/UI/ViewModels/CrudList/SearchDebouncer.cs` | 2 |
| `MyVocaList/UI/ViewModels/CrudList/CrudListSelection.cs` | 3 |
| `MyVocaList/UI/ViewModels/CrudList/CrudListDeleteConfirmation.cs` | 4 |
| `MyVocaList/UI/ViewModels/CrudList/CrudListItemActions.cs` | 5 |
| `MyVocaList/UI/ViewModels/CrudList/CrudListLoader.cs` | 6 |
| `MyVocaList/UI/Components/CrudListView.xaml(.cs)` | 8 to 11 |
| `MyVocaList/UI/Components/Lists/CrudList/ListSelectionMirror.cs` | 9 |
| `MyVocaList/UI/Components/Lists/CrudList/CrudListSkeleton.xaml(.cs)` | 10 |
| `MyVocaList/UI/Components/Lists/CrudList/CrudListConfirmPanel.xaml(.cs)`, `CrudListItemActionsPanel.xaml(.cs)` | 11 |

Other new tests: `Tests/Unit/ViewModels/CrudListLoaderTests.cs` (6), `Tests/Architecture/CrudListViewBindingTests.cs` (8),
`Tests/Unit/Components/ListSelectionMirrorTests.cs` (9). Each host interface lives in its collaborator's file.

---

# Part 1: ViewModel

Tasks 1 to 6 all edit `CrudListViewModelBase.cs`, so they run one after another.

### Task 1: Gap tests, then dead code

**Files:** create `CrudListBehaviourTests.cs`; modify `CrudListViewModelBase.cs`, `CrudListPageBase.cs`.

1. Write these tests against today's code, through public members of one private test ViewModel with gated fetches:
   - REQ-CLSP-09 `ConfirmTappedTwice_DeletesOnce`: two `ConfirmActionCommand.Execute` calls while the delete waits → one batch.
   - REQ-CLSP-06 `LoadMoreFails_NextLoadMoreFetchesTheSamePage`: after a first page, page 2 throws; `IsRefreshing` is false; the next
     load-more asks for page 2 again and its rows are added.
   - REQ-CLSP-07 `FirstLoadFails_EndsTheSkeletonAndReachesTheCaller`: `InitializeAsync` throws the fetch exception and
     `IsInitialLoading` is false.
   - REQ-CLSP-09 `SelectAll_AfterMoreRowsLoaded_SelectsTheNewRowsToo`: all of page 1 selected, page 2 loads, select all →
     `SelectedCount` equals all rows.
   - REQ-CLSP-08 `SearchTextOfSpaces_FetchesWithoutAQuery`: the fetched query is null.
   - REQ-CLSP-06, -07 `KeystrokeWhileAnOlderLoadFetches_DropsTheOlderRows`: `InitializeAsync` is fetching, `SearchText` changes, the
     first fetch is released at once → its rows never appear and `IsInitialLoading` stays true. The search fetch stays gated.
2. Run them: all pass on today's code. Prove each one as the global constraints say. For the last, break `IsSuperseded`.
3. Commit: `test: cover CRUD list behaviour that had no test`.
4. Search for `OnAfterLoad`, `PHASE2-INSTRUMENTATION` and `[PageLoad]` in `MyVocaList/` and `Tests/` with `git grep` and with a
   Python walk. Expected: `OnAfterLoad` only at its declaration and one call; the markers only in the two files.
5. Remove `OnAfterLoad` and its call, every marked timing block, and the fields and helpers only they use
   (`_ctorTimestamp`, `ElapsedMs`). Keep `_logger`. Turn `_totalCount` into a local in each method.
6. Run the full suite and the Android build. Expected: all pass, 0 errors.
7. Commit: `refactor: remove unused CRUD list hook and page-load timing`.

### Tasks 2 to 5: one collaborator each

Same steps for each task, and no new tests: the existing tests and task 1 prove the behaviour.

1. Create the class with the signature in `design.md § Interfaces`, by moving the code named below.
2. Implement its host interface in the base, forward to the collaborator, and delete the moved code.
3. Run the four CRUD list test classes, `CrudListBehaviourTests` and `LoadingHold*`. Then the full suite.
4. Commit with the message below.

| Task | Class | Code to move | Watch for | Commit |
|---|---|---|---|---|
| 2 | `SearchDebouncer` | `TriggerSearchDebounce`, `_searchCts` | Caller order: `Cancel()`, `BeginShimmeredLoad()`, `Start(ct => LoadFirstPageAsync(ct, generation))`. `Start` does not cancel. The task is started without the token, so its `finally` always disposes the source. Keep the message `"CRUD list search failed"` | `refactor: move the CRUD list search delay to SearchDebouncer` |
| 3 | `CrudListSelection<TItem>` | The four clear blocks, `ToggleSelectAll`, `ToggleItemSelection`, `BeginSelection` | Mode is set before the item is added. The load block keeps its `SelectedItems.Count > 0` check. `parameter is not TItem` stays in the base | `refactor: move CRUD list selection to CrudListSelection` |
| 4 | `CrudListDeleteConfirmation<TItem>` | `RequestDelete`, `ExecuteConfirmActionAsync`, `DismissConfirmSheet`, `_pendingConfirmAction` | Take the action, close the sheet, then run it with `Task.Run`; clear the selection after the delete | `refactor: move the CRUD list delete confirmation to its own class` |
| 5 | `CrudListItemActions<TItem>` | `OpenItemActions`, `OpenItemMenu`, `CloseItemActions`, `EditItemAsync`, `DeleteItem`, `ExecuteItemMenuActionAsync` | Create it before the commands that read `ItemActionsTarget`. `OpenMenu` notifies before opening; `OpenSheet` does not notify. `OnIsItemMenuOpenChanged(false)` calls `ClearTarget()`. Menu entries, `HandleBack`, tap and long-press rules stay in the base | `refactor: move CRUD list item actions to CrudListItemActions` |

### Task 6: `CrudListLoader<TItem>`

**Files:** create `CrudListLoader.cs`, `CrudListLoaderTests.cs`; modify `CrudListViewModelBase.cs`.

1. Write the failing tests with a fake host that queues `RunOnUiThread` actions until the test drains them:
   - REQ-CLSP-06 `FirstPage_NewerLoadStartsBeforeItsRowsApply_AppliesNothing`, a theory with two rows: the newer load is a refresh
     (query generation), or only `BeginSkeletonLoad()` (load generation).
   - REQ-CLSP-06 `LoadMore_NewerFirstPageStartsBeforeItsRowsApply_AppendsNothing`: after a completed first page, the append block is
     queued, a first-page load starts, the queue drains → nothing appended, refreshing set to false.
2. Run them. Expected: build error, type missing.
3. Move `LoadFirstPageAsync`, `BeginShimmeredLoad`, the generation checks and `LoadMoreAsync`. Keep every check where it is:
   after the fetch and again inside the UI block. Keep both `Task.Run` offloads around fetch and `ToList()`.
4. The base implements `ApplyFirstPage` in the order of `design.md § Interaction flows`, step 5. `InitializeAsync` keeps
   `BeginSkeletonLoad`, `Task.Yield`, load. `RefreshAsync` and `ReloadAsync` stay as protected members that call the loader.
5. Run the new tests. Prove them by removing the check inside each UI block.
6. Run the CRUD list, `CrudListBehaviourTests` and `LoadingHold*` classes five times, because they depend on timing. Then the full
   suite and the Android build.
7. Commit: `refactor: move CRUD list loading to CrudListLoader`.

### Task 7: Close part 1

1. Check REQ-CLSP-02 and 03: the base has no `CancellationTokenSource`, generation counter, page counter or `Func<Task>` field, and
   no new `partial` file of either type exists.
2. Check REQ-CLSP-04 and 05: `git diff develop --stat` lists only the base, `CrudListPageBase`, new files and new tests; a
   reflection dump of the public and protected members of the base on both branches differs only by `OnAfterLoad`.
3. Independent review of the whole part against the spec, including that every cancellation source is disposed.
4. Emulator smoke test on the five lists: cold start, search, clear search, load more, pull-to-refresh, select, select all,
   delete one, item menu Edit and Delete, back in each state.
5. Merge to `develop`, run the full suite there, push, write the task-log entry with the AC matrix. Tell the session
   `reduce-test-suite` that part 1 is on `develop`: it holds the four CRUD list test files until then.

---

# Part 2: View

Starts after task 7 and after the other session's `SearchBar` and `FloatingToolbar` changes are on `develop`. First merge
`develop` into the branch, repeat the consumer map, and save the "before" APK and the screenshots of REQ-CLSP-10.

### Task 8: Binding check

**Files:** create `Tests/Architecture/CrudListViewBindingTests.cs`; modify `CrudListView.xaml`.

1. Write the test `Bindings_NameExistingMembers` (REQ-CLSP-11), a theory over a table of file and root type. It finds the repo root
   by walking up to `MyVocaList.sln`, reads each `{Binding …}` including nested braces, and looks the path up by reflection on: the
   root type for `x:Reference self`; the named type for `RelativeSource AncestorType`; otherwise `ICrudListViewModel` with its base
   interfaces. It lists every `file: member` not found. For `CrudListView.xaml` it also asserts that each of the three kinds was
   found, so a broken reader cannot pass. Today: 21 on the ViewModel, 12 on `self`, 2 on `SfButton`.
2. Run it: passes. Change one binding name, run it: fails and names the member. Restore the name.
3. Add `x:DataType` for `ICrudListViewModel` on the root, for `CrudListView` on the 12 `x:Reference self` bindings, and for
   `SfButton` on the 2 `RelativeSource` bindings.
4. Android build with `--no-incremental`. Expected: 0 errors; no XC0022 to XC0025 line names `CrudListView.xaml`.
5. Full suite. Commit: `refactor: type the CrudListView bindings and test them`.

### Task 9: `ListSelectionMirror`

**Files:** create `ListSelectionMirror.cs`, `ListSelectionMirrorTests.cs`; modify `CrudListView.xaml.cs`.

1. Write the failing tests (REQ-CLSP-09) with a fake host and plain observable collections:
   - `SourceChange_IsCopiedToTheListOnlyWhileSelecting`: selecting → same items; not selecting → the list is empty.
   - `UserChange_UpdatesTheSourceOnceAndDoesNotRefillTheList`: removed items leave, added items appear once even if already there, the
     list collection raises no change, and the count is reported.
   - `GuardedModeSwitch_ClearsTheListButNotTheSource`.
   - `NewSource_StopsFollowingTheOldOne`.
2. Run them. Expected: build error, type missing.
3. Move the code. `CrudListView` implements the host interface explicitly and keeps the event handlers as one-line forwards.
   Selection mode still clears the search focus first.
4. Prove the tests, then full suite and Android build. Commit: `refactor: move CRUD list selection sync to ListSelectionMirror`.

### Task 10: `CrudListSkeleton`

**Files:** create `CrudListSkeleton.xaml(.cs)`; modify `CrudListView.xaml(.cs)`, `CrudListViewBindingTests.cs` (new table row).

1. Move the skeleton grid, its comment, the pulse constants and `ApplySkeletonPulse`. `IsActive` (bool, default false) sets
   `IsVisible` and starts or stops the pulse; the pulse repeats while `IsActive` is true. The root starts with `IsVisible="False"`,
   because the change handler does not run for the default value.
2. Use it as `<crudList:CrudListSkeleton IsActive="{Binding IsInitialLoading}" />` at the same place in the grid, and remove the
   `IsInitialLoading` case from `CrudListView`.
3. Full suite, Android build. Commit: `refactor: move the CRUD list loading placeholder to CrudListSkeleton`.

### Task 11: Sheet panels

**Files:** create `CrudListConfirmPanel.xaml(.cs)`, `CrudListItemActionsPanel.xaml(.cs)`; modify `CrudListView.xaml`,
`CrudListViewBindingTests.cs` (two table rows).

1. Move the content of each `BottomSheetContent` unchanged, with `x:DataType` for `ICrudListViewModel`. The `SfBottomSheetMenuItem`
   style moves to the item actions panel, with its two `SfButton` bindings. The `SfBottomSheet` elements, their ratios and their nesting stay in `CrudListView`.
   The binding test's check that an `SfButton` binding was found moves with those bindings: it is asserted on the item actions panel,
   together with the ViewModel kind. `CrudListView.xaml` keeps the other two kinds.
2. Build after each file. Then the full suite and the Android build with `--no-incremental`, checked as in task 8 step 4.
3. Commit: `refactor: move the CRUD list sheet contents to their own panels`.

### Task 12: Close part 2

1. Independent review of the whole part against the spec, with the per-consumer risk table.
2. Emulator: repeat the "before" steps with the new build, and compare the screenshots of the five lists state by state.
3. Merge to `develop`, run the full suite there, push, write the task-log entry, update `component-safety-gate.md` if a new
   component has a second consumer, and update the living docs that describe the list code.
4. Hand over the phone check to Helder. The item stays In Progress until Helder confirms it.
