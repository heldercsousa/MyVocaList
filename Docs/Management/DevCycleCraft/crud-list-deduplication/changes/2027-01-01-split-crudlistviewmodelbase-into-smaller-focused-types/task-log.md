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

---
## Task: Part 2, `CrudListView` (tasks 8 to 12)
**Plan:** [plan.md](plan.md)
**Status:** To Review
**Started:** 01/02/2027
**Completed:** 01/02/2027

`CrudListView` went from 263 to 202 lines of XAML and from 487 to 381 lines of code-behind. Four internal types now hold the
loading placeholder, the contents of the two sheets and the selection sync; the public surface is unchanged.

### Changed files:
- `MyVocaList/UI/Components/CrudListView.xaml`, `CrudListView.xaml.cs`: keep the layout and the bindable properties, and use the new types
- `MyVocaList/UI/Components/Lists/CrudList/ListSelectionMirror.cs`: new, keeps the Syncfusion list and the ViewModel selection equal
- `MyVocaList/UI/Components/Lists/CrudList/CrudListSkeleton.xaml(.cs)`: new, loading placeholder and its pulse
- `MyVocaList/UI/Components/Lists/CrudList/CrudListConfirmPanel.xaml(.cs)`: new, content of the confirm sheet
- `MyVocaList/UI/Components/Lists/CrudList/CrudListItemActionsPanel.xaml(.cs)`: new, content of the item actions sheet
- `Tests/Unit/Components/ListSelectionMirrorTests.cs`: new, two-way sync without echoes
- `Tests/Architecture/CrudListViewBindingTests.cs`: new, every binding in the four XAML files names an existing member
- `.claude/library/crud-listview.md`, `crud-supporting.md`, `component-safety-gate.md`: point to the new files

### Verification evidence
- Build: PASS. Android: 0 errors, the same 5 warnings as before
- Tests: PASS (1,803 tests, 0 failed), run on the branch with `develop` merged in; the merge commit has the same file tree.
  The total is lower than in part 1 because of the test suite reduction on `develop`
- Post-edit re-read: confirmed, per task review and a final review of the whole part (no Critical or Important finding)
- Spec compliance: confirmed, `requirements.md` and `design.md`
- Emulator (Android 16), same steps on the builds before and after part 2, screenshots compared pixel by pixel below the status bar:

| List | States compared | Result |
|---|---|---|
| Venues, Singers | rows, empty, no results, search cleared, selection, confirm sheet, after cancel, after back, item actions sheet, item menu | Same |
| Queue | the same states | Same |
| Artists, Songs | the same states without the item menu, which these lists do not have | Same |

  - 50 of the 53 pictures are identical. The other three (search cleared on Venues, Singers and Queue) differ only in the text
    cursor and the keyboard's suggestion bar.
  - Loading placeholder, compared by eye from screenshots and screen recordings because it pulses: appears, pulses and gives way
    to the rows on Singers, a filter change on Artists and a search on Venues, as before. Seen on Songs and Queue too. The cold
    start on Venues was recorded on the merged build.
  - Selection on Venues, same on both builds: select all then deselect one, load more with 19 selected, back, row tap, refresh
    with two selected, item actions sheet opened twice with a drag in between.

**Not exercised on the device in part 2:** the exit sheet on Venues, a filter change during a search, Songs opened from an artist,
return from the song form, the feedback message on Queue, and leaving a list while it is still loading.

### Consumer map and risk
| Consumer | Risk after the change | Evidence |
|---|---|---|
| `VenuesPage` | Low: back order, placeholder at cold start | Pictures after back; recording of the cold start. Exit sheet not exercised |
| `PeoplePage` | Low: selection, menu, delete confirm | Pictures |
| `ArtistsPage` | Low: filter chips stay covered by the sheets | Pictures, recording of a filter change |
| `SongsPage` | Low: reload on return, opened from an artist | Pictures of the list. Neither flow exercised on the device |
| `QueuePage` | Low: feedback message row, disabled menu actions | Pictures, including the item menu. Feedback message not exercised |

### Known issues, present before this change and left as they were
The four listed under part 1.

### AC traceability
| AC ID | Criterion (short) | Implementation location | Test method |
|-------|-------------------|------------------------|-------------|
| REQ-CLSP-01 | One type per job (view side) | `UI/Components/Lists/CrudList/` | Inspection: structure, no behaviour to test |
| REQ-CLSP-03 | No `partial` split | `CrudListView` | Inspection |
| REQ-CLSP-04 | Same bindable properties | `CrudListView.xaml.cs` | Inspection in the final review |
| REQ-CLSP-05 | Derived ViewModels, pages and existing tests unedited | `git diff --stat` | Inspection: only the files above |
| REQ-CLSP-09 | Same selection and count (view side) | `ListSelectionMirror` | `ListSelectionMirrorTests` (4 tests); emulator |
| REQ-CLSP-10 | Same screens before and after | `CrudListView` and its parts | Emulator comparison above |
| REQ-CLSP-11 | A wrong binding name fails a test | `CrudListView` and its parts | `CrudListViewBindingTests.Bindings_NameExistingMembers`; no XC0022 to XC0025 warning in the Android build |
