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

### Checkpoint

- **Now:** T1, rule changes.
- **Next:** T2, baseline and Stryker trial.
- **Files:** `README.md`, `tasks.md`, `removal-list.md` in this folder.
