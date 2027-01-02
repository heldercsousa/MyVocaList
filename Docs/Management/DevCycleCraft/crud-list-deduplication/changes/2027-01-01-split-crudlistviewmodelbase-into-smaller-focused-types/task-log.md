# Task log: split the shared CRUD list code

---
## Task: Part 1, `CrudListViewModelBase` (tasks 1 to 7)
**Plan:** [plan.md](plan.md)
**Status:** To Review
**Started:** 01/01/2027
**Completed:** 01/02/2027

`CrudListViewModelBase` went from 598 to 324 lines. Five internal classes now hold its jobs; the public surface is unchanged.

### Changed files:
- `MyVocaList/UI/ViewModels/CrudListViewModelBase.cs`: keeps the bindable state and commands, and hands each job to a collaborator
- `MyVocaList/UI/ViewModels/CrudList/CrudListLoader.cs`: new, first page, load-more and the protection against stale rows
- `MyVocaList/UI/ViewModels/CrudList/SearchDebouncer.cs`: new, search delay and its cancellation sources
- `MyVocaList/UI/ViewModels/CrudList/CrudListSelection.cs`: new, select, select all, clear
- `MyVocaList/UI/ViewModels/CrudList/CrudListDeleteConfirmation.cs`: new, pending delete and its confirm sheet
- `MyVocaList/UI/ViewModels/CrudList/CrudListItemActions.cs`: new, item menu and item actions sheet
- `MyVocaList/UI/Pages/Base/CrudListPageBase.cs`: temporary timing code removed
- `Tests/Unit/ViewModels/CrudListBehaviourTests.cs`: new, six gaps the older tests left open
- `Tests/Unit/ViewModels/CrudListLoaderTests.cs`: new, a newer load that starts between a fetch and its UI update
- `.claude/library/code-style-reference.md`, `constraints-reference.md`, `crud-listview.md`: point to the new files. The
  constraint entry also no longer names the static load gate, which `ad186d57` had already removed

ITF lane: `7fdbe89b`, one wrong comment in `CrudListLoader.cs`, found by the final review.

### Verification evidence
- Build: PASS. Android: 0 errors, the same 5 warnings as before
- Tests: PASS (2,807 tests, 0 failed), run on the merged code. Before the merge, 67 timing-sensitive tests also passed five times in a row
- Post-edit re-read: confirmed, per task review and a final review of the whole part (no Critical or Important finding)
- Spec compliance: confirmed, `requirements.md` and `design.md`. REQ-CLSP-10, REQ-CLSP-11 and the view side of REQ-CLSP-01 and 09 belong to part 2
- Emulator (Android 16, branch build 0.3.0-alpha.0.372, before the merge with `develop`):

| List | Checked | Result |
|---|---|---|
| Venues | cold start, search, clear, load more, refresh, select one and all, back in each state, item menu, delete cancelled and confirmed, delete of a selection, edit, checkbox with the keyboard open | PASS |
| Singers | the same flows with few rows; a delete refused because of queue history | PASS. A successful delete was not exercised |
| Artists | the same flows, filter, delete of a selection | PASS |
| Songs | empty state, create, select, search, refresh, edit, delete of a selection | PASS |
| Queue | select, search, refresh, item menu of Started and Finished events (Edit and Delete disabled), edit and delete of a Created event | PASS |

Load more was reached only on Venues, the one list with more than a page of rows.

### Known issues, present before this change and left as they were
- BUG-117 and BUG-118, registered during this work.
- The loading skeleton can stay on when a refresh starts between a search's fetch and its UI update (`CrudListLoader.cs`).
- A load-more during a refresh that is still fetching can append page 2, and the next load-more then skips a page (`CrudListLoader.cs`).

### AC traceability
| AC ID | Criterion (short) | Implementation location | Test method |
|-------|-------------------|------------------------|-------------|
| REQ-CLSP-01 | One type per job (ViewModel side) | `UI/ViewModels/CrudList/` | Inspection: structure, no behaviour to test |
| REQ-CLSP-02 | No cancellation source, counter or pending action in the base | `CrudListViewModelBase` | Inspection |
| REQ-CLSP-03 | No `partial` split | `CrudListViewModelBase` | Inspection |
| REQ-CLSP-04 | Same public and protected members | `CrudListViewModelBase` | Member dump of both builds: only `OnAfterLoad` differs |
| REQ-CLSP-05 | Derived ViewModels, pages and existing tests unedited | `git diff --stat` | Inspection |
| REQ-CLSP-06 | Older loads never apply over newer ones | `CrudListLoader` | `CrudListLoaderTests.FirstPage_NewerLoadStartsBeforeItsRowsApply_AppliesNothing`, `.LoadMore_NewerFirstPageStartsBeforeItsRowsApply_AppendsNothing`; `CrudListBehaviourTests.KeystrokeWhileAnOlderLoadFetches_DropsTheOlderRows`, `.LoadMoreFails_NextLoadMoreFetchesTheSamePage`; `CrudListStaleLoadTests` |
| REQ-CLSP-07 | Skeleton until the newest load ends | `CrudListLoader` | `CrudListBehaviourTests.FirstLoadFails_EndsTheSkeletonAndReachesTheCaller`; `LoadingHoldShimmerTests` |
| REQ-CLSP-08 | Only the last search text is fetched; sources disposed | `SearchDebouncer` | `CrudListStaleLoadTests.TypingFasterThanTheDebounce_KeepsTheShimmerOnUntilTheLastSearchApplies`, `CrudListViewModelBaseTests.SearchText_Changed_DebouncesIntoFetchWithTrimmedQuery`; `CrudListBehaviourTests.SearchTextOfSpaces_FetchesWithoutAQuery`. Disposal: inspection |
| REQ-CLSP-09 | Same selection and count (ViewModel side) | `CrudListSelection`, `CrudListDeleteConfirmation` | `CrudListBehaviourTests.SelectAll_AfterMoreRowsLoaded_SelectsTheNewRowsToo`, `.ConfirmTappedTwice_DeletesOnce`; `CrudListViewModelBaseTests` selection and back tests |
| REQ-CLSP-12 | Timing code removed | `CrudListViewModelBase`, `CrudListPageBase` | Inspection: no `PHASE2-INSTRUMENTATION` left |
