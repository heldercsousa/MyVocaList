# Task Log — unsaved-changes guard

### Checkpoint (live — overwrite on each ping)
**Pinged:** 2026-12-11
**Branch / worktree:** develop (docs) / one agent worktree per running task
**Step:** tasks 2-4 running
**Build/test state:** develop after task 1: 2410/2410, Android build 0 errors
**Next command:** merge tasks 2-4, then task 5
**Context manifest:** requirements.md, design.md, tasks.md

## Task 1 — interface, sheet, song form — Status: To Review
Commit 7f6a0cd4. Red phase was a compile failure only. Not run on a device yet. An artist pre-filled by navigation does not count as a change.

### Changed files
- Domain/ServicesInterfaces/IUnsavedChangesForm.cs, ISharedLinkForm.cs
- MyVocaList/UI/Components/Sheets/LeaveQuestion.cs, UnsavedChangesSheet.xaml(.cs)
- MyVocaList/UI/Pages/Songs/SongFormPage.xaml(.cs)
- MyVocaList/UI/ViewModels/SongFormViewModel.cs
- Tests/Unit/ViewModels/SongFormViewModelUnsavedChangesTests.cs
