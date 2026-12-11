# Task Log — unsaved-changes guard

### Checkpoint (live — overwrite on each ping)
**Pinged:** 2026-12-11
**Branch / worktree:** develop (docs) / one agent worktree per running task
**Step:** tasks 2 and 5 running in one agent
**Build/test state:** develop after tasks 1, 3, 4: 2448/2448
**Next command:** merge the agent branch, then emulator check and deploy
**Context manifest:** requirements.md, design.md, tasks.md

## Task 1 — interface, sheet, song form — Status: To Review
Commit 7f6a0cd4. Red phase was a compile failure only. Not run on a device yet. An artist pre-filled by navigation does not count as a change.

### Changed files
- Domain/ServicesInterfaces/IUnsavedChangesForm.cs, ISharedLinkForm.cs
- MyVocaList/UI/Components/Sheets/LeaveQuestion.cs, UnsavedChangesSheet.xaml(.cs)
- MyVocaList/UI/Pages/Songs/SongFormPage.xaml(.cs)
- MyVocaList/UI/ViewModels/SongFormViewModel.cs
- Tests/Unit/ViewModels/SongFormViewModelUnsavedChangesTests.cs

## Task 3 — venue form — Status: To Review
Commit cbe4856e. No red run. A picture fetched from a picked place counts as a change. The `venueName` route value applies once. INavigationService is now injected. Develop after merge: 2448/2448. Not run on a device yet.

### Changed files
- MyVocaList/UI/ViewModels/VenueFormViewModel.cs
- MyVocaList/UI/Pages/Venues/VenueFormPage.xaml(.cs)
- Tests/Unit/ViewModels/VenueFormViewModelUnsavedChangesTests.cs (new; two existing venue test factories take the new dependency)

## Task 4 — person form — Status: To Review
Commit ee882d34. No red run. PersonEmail became a manual property. Back does not explicitly close the name drop-down. `UnsavedChangesSheet.Close()` hides a base member (build warning, not fixed: the sheet is governed). Not run on a device yet.

### Changed files
- MyVocaList/UI/ViewModels/PersonFormViewModel.cs
- MyVocaList/UI/Pages/People/PersonFormPage.xaml(.cs)
- Tests/Unit/ViewModels/PersonFormViewModelUnsavedChangesTests.cs (new)
