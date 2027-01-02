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

Running on 2027-01-02. Nothing is merged to `develop`.

- **Areas A, B, C:** done, leftovers cleared, merged into `task/test-suite-reduction`.
- **Area D:** song, venue and backup repositories done (`task/tsr-d3`). Still open: artist and singer repositories plus migrations (`task/tsr-d2`), venue and undo service tests (`task/tsr-d`).
- **Six refused files:** Helder approved the commit on 2027-01-02, now `bfc26183` on `task/tsr-d`.
- **Next:** merge `tsr-d2` and `tsr-d`, compare removed tests with `removal-list.md`, then T4 (Stryker before and after on `Services`, branch coverage for view models, break BUG-024, 055, 067, 085 and 088 on purpose).
- **T3e** waits for part 1 of the CRUD list split on `develop`.
- **Reading the list:** `!` and `KEEP ONLY` mean delete, even without an equal survivor. Several ACs in one test is fine.
- **Files:** `README.md`, `tasks.md`, `removal-list.md` in this folder.

### Kept although listed

| Test | Reason |
|---|---|
| `SharedVideoServiceTests.PrefillAsync_OnlyNoise_EmptyTitle` | Its survivor does not prove the same thing |
| `PersonFormViewModelUnsavedChangesTests.ConfirmLeave_ThroughInterface_ReturnsTheAnswer` | Its survivor does not prove the same thing |
| `SongRepositoryTests.DeleteAsync_MultipleSongs_AllRemoved` | No other test deletes several songs at once |
| `SongRepositoryArtistTrigramTests.SearchTitleCandidatesForArtistAsync_RespectsArtistScopeAndTake` | No other test proves the limit |

### Tests to watch

- `LyricsPlaceholder_ReadsLookingWhilePending_IdleOtherwise_AndIsNotifiedAtBothEnds` failed once, then passed nine runs. Cause unknown.
- One more full run in area D had a single failure that passed on rerun. The test name was not recorded.
