# Task log: test suite reduction

## Audit (2027-01-01)

- Four read-only auditors read every test file in full, one area each, with one rubric.
- A script compared the removal list with the code: 2,358 methods found, every named test exists, no survivor is also deleted.
- Samples from each report were compared with the test code. Two duplicates made a check their survivor lacked, hence the rule to move unique checks first.

### Conflicts between the audits, resolved

| Problem | Decision |
|---|---|
| Both copies of the singer search minimum-length check were marked for deletion | Keep the two in `PersonServiceTests` |
| `BackupServiceReadScopeTests.SuccessiveReads_...` named a deleted survivor | Survivor is `ExecuteAsync_TwoOverlappingUnitsOfWork_SeeDistinctContexts` |
| `Normalize_MalformedVenueReference` named a check of another method | Add a malformed venue row to the merged `Normalize` test |
| BUG-024 was deleted in two areas, each naming the other | Create `SaveAsync_EditMode_AfterHydration_SendsAllStoredFields` first |
| `ArtistServiceReadScopeTests` kept one test of `GetDeleteConfirmationAsync` | No app code calls it, so the whole file goes |

## T1 and T2 (2027-01-01)

- Rules changed on `task/test-suite-reduction`, wording approved by Helder.
- Baseline: 2,797 cases from 2,358 methods pass in 59 s.
- Stryker.NET 5.3.0 analyses `Services` but not the MAUI project, so view models are compared by branch coverage.

### Checkpoint

Done. Helder approved the merge on 2027-01-02 and it is on `develop` (`c5b04d91`).

- **Checked on the merged code:** 1,795 cases pass, 0 fail. The branch and `develop` hold the same code.
- **Counts at the merge:** 1,130 test methods. The table below was measured just before three queue fixes on `develop` added 5 more.
- **Files:** `README.md`, `tasks.md`, `removal-list.md` in this folder.

### Result

| | Before | After |
|---|---|---|
| Test methods | 2,358 | 1,125 |
| Cases run | 2,797 | 1,790 |
| Lines under `Tests/` | 47,213 | 31,043 |

The "after" column includes the tests the CRUD list split added on 2027-01-02.

### Coverage comparison

Final run: lines 86.1% to 84.4%, branches 67.7% to 65.8%. The suite runs in 26 s, before 59 s. Every lost line outside the migrations was read. Most are rollback code, code nobody calls, titles and rare fallbacks. Five losses mattered and have a test again, each seen to fail on broken code:

| Behaviour | Test |
|---|---|
| Shared video whose song is not in the library | `ResolveTargetAsync_NoSameTitleAndArtist_AddMode` |
| Deleting songs from the list | `DeleteSongsAsync_TwoOfThreeSongs_DeletesOnlySelectedAndReportsCount` |
| Map coordinates under pt-BR | `PickOnMap_UnderPortugueseBrazil_RouteCarriesDecimalPointCoordinates` |
| Suggested singer without email and birthday | `SuggestionSelected_ReplacesFormAndCarriesBirthday` |
| Text too short to search | `Search_BelowMinimumLength_ReturnsNullWithoutAskingTheSource` |

### Old bugs brought back on purpose

BUG-024, 055, 067, 085 and 088 were each broken again in a throwaway worktree. At least one remaining test failed every time. BUG-067, 085, 095 and 098 each keep a test on a real SQLite database.

### Planted bugs (Stryker.NET)

- Reduced suite, six services: 69% of 963 planted bugs caught (828 tried, 135 in code no test reaches).
- The same run on the original suite was stopped by the system: memory was low. So there is no score to compare with.
- Instead, the missed bugs a user could notice were compared with the checks in the removed tests, by reading. One was caught before and is missed now: filling an artist's picture after choosing an existing artist. The app no longer sends that picture, so no test came back.
- Found on the way, and older than this work: no test notices when remove, mark absent or promote forgets to save the queue. Added to the follow-up on missing tests.

### Kept although listed

| Test | Reason |
|---|---|
| `SharedVideoServiceTests.PrefillAsync_OnlyNoise_EmptyTitle` | Runs the real service path for a title with no name left |
| `PersonFormViewModelUnsavedChangesTests.ConfirmLeave_ThroughInterface_ReturnsTheAnswer` | Goes through the interface the app uses to ask a form |
| `SongRepositoryTests.DeleteAsync_MultipleSongs_AllRemoved` | Kept before the service test for deleting songs existed |
| `SongRepositoryArtistTrigramTests.SearchTitleCandidatesForArtistAsync_RespectsArtistScopeAndTake` | No other test proves the limit |
| `PersonServiceTests.UpdatePersonAsync_InvalidName_ReturnsFalse` | Only test that an edit checks the name |
| `PersonServiceTests.UpdatePersonAsync_NameOnlyRenameWithoutOtherNamesake_Saves` | Proves the singer is not its own duplicate. Caught BUG-088 |
| `PersonServiceTests.DeletePersonsAsync_ValidIds_DeletesAndReturnsSuccess` | Only test that deletes two singers at once |
| `ImageStoreTests.ResolveDisplaySource_Local_UsesStoreRoot` | Proves the store uses its own folder |
| `NominatimGeocodingProviderTests.SearchAsync_ElementWithUnparsableCoordinates_IsSkipped` | Its survivor covers reverse lookup, not search |
| `CrudListViewModelBaseTests.EditItem_FromMenu_ClosesMenuAndNavigatesToTarget` | Its survivor covers the sheet, not the menu |
| `CrudListViewModelBaseTests.DismissItemMenu_ClosesMenuWithoutSideEffects` | Uses another entry point than its survivor |

### For the CRUD list split

`SearchText_RapidChanges_OnlyFetchesFinalQuery`, its evidence for REQ-CLSP-08, is merged into `CrudListStaleLoadTests.TypingFasterThanTheDebounce_KeepsTheShimmerOnUntilTheLastSearchApplies`. The branch updates that row in its task-log.

### Tests to watch

- `LyricsPlaceholder_ReadsLookingWhilePending_IdleOtherwise_AndIsNotifiedAtBothEnds` failed once, then passed nine runs. Cause unknown.
- One more full run in area D had a single failure that passed on rerun. The test name was not recorded.
