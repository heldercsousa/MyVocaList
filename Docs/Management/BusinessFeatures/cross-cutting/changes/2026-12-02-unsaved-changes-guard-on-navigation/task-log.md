# Task Log — unsaved-changes guard

### Checkpoint (live — overwrite on each ping)
**Pinged:** 2026-12-11
**Branch / worktree:** develop
**Step:** all tasks done and deployed; waiting for Helder's on-device check
**Build/test state:** ace7b2d1: 2470/2470, Android build 0 errors
**Next command:** none; on the phone, check Edit Venue with the keyboard open, then the top back arrow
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

## Task 2 — artist form — Status: To Review
Commit d40aea46. No red run. 17 tests.

### Changed files
- MyVocaList/UI/ViewModels/ArtistFormViewModel.cs
- MyVocaList/UI/Pages/Artists/ArtistFormPage.xaml(.cs)
- Tests/Unit/ViewModels/ArtistFormViewModelUnsavedChangesTests.cs (new)

## Task 5 — flyout Exit — Status: To Review
Commit 46198aec. Red run done. 5 tests. INavigationService gained `CloseFlyout`, `GetChangedForms`, `PopToAsync`, `PopToRootAsync` so Exit is testable without Shell.Current. One new test first hung because it never answered the sheet; no existing test changed.

### Changed files
- MyVocaList/UI/ViewModels/AppShellViewModel.cs
- MyVocaList/UI/Services/NavigationService.cs and its INavigationService interface
- Tests/Unit/ViewModels/AppShellViewModelExitTests.cs (new)

## Task 7 — keyboard closes before the question — Status: To Review
Commit 8f788fc7, merged as ace7b2d1. 2470/2470, Android build 0 errors. No new test (UI-only). Checked on the S23 Ultra on 2026-12-11 (build 0.3.0-alpha.0.184, installed over the old one, data kept): with the keyboard open, the top back arrow closes it and shows both buttons on New Venue, New Song, Add person and Add artist; Keep editing keeps the text; Discard leaves. A shared YouTube link over a changed New Song form asks "Discard unsaved changes?"; Leave opens the shared video as a new song. Nothing was saved.

### Changed files
- MyVocaList/UI/Services/SoftKeyboard.cs (new)
- MyVocaList/UI/Pages/Artists/ArtistFormPage.xaml.cs
- MyVocaList/UI/Pages/People/PersonFormPage.xaml.cs
- MyVocaList/UI/Pages/Songs/SongFormPage.xaml.cs
- MyVocaList/UI/Pages/Venues/VenueFormPage.xaml.cs

## Task 6 — emulator check and deploy — Status: To Review
Debug APK uploaded 2026-12-11: `MyVocaList/releases/com.myvocalist-debug-20261211-041256-ace7b2d1.apk` (v0.3.0-alpha.0-638-gace7b2d1).

Emulator, develop build before task 7:
- Pass: Venue new (clean Back, changed Back, Back on the question, Keep editing, Discard); Singer edit (clean, Cancel, Keep editing, edge-swipe Back, Discard); Artist edit (clean, Remove picture asks, Discard keeps the picture); Song edit (clean song with picture, Remove picture asks, Discard keeps the picture); menu Exit with nothing changed.
- Shared link over a changed venue form: the song opens on top, the venue text is still there on return.
- Fail, fixed by task 7: with the keyboard open, the top back arrow showed the question under the keyboard.
- Not checkable by hand: REQ-GUARD-08 with a changed form (the menu cannot be opened from a form); unit tests only.
- Not checked: the shared-link question itself, a new artist, the phone.

### Acceptance criteria traceability
| AC | Implementation | Example test (of those tagged) |
|----|----------------|--------------------------------|
| REQ-GUARD-01 | form ViewModel snapshots | HasUnsavedChanges_NewFormUpload_IsTrue |
| REQ-GUARD-02 | form ViewModel snapshots | HasUnsavedChanges_NameReverted_IsFalse |
| REQ-GUARD-03 | form ViewModel snapshots | HasUnsavedChanges_LookedUpPhoto_IsFalse |
| REQ-GUARD-04 | form pages, UnsavedChangesSheet | Cancel_ChangedForm_AsksAndStaysUntilAnswered; keyboard clause: manual check pending |
| REQ-GUARD-05 | form ViewModels | Cancel_KeepEditing_StaysWithValues |
| REQ-GUARD-06 | form ViewModels | Cancel_CleanForm_LeavesWithoutAsking |
| REQ-GUARD-07 | form ViewModels | Save_ChangedForm_LeavesWithoutAsking |
| REQ-GUARD-08 | AppShellViewModel | Exit_ChangedForm_BringsItToTopThenAsks |
| REQ-GUARD-09 | SongFormViewModel | SharedLinkQuestion_KeepsItsWording |

### Phone check, Find videos (S23 Ultra, 2026-12-11, driven over adb)
- Edit Song > Search on YouTube: results list loads; the system Back button and the top arrow both return to the song form (not YouTube history).
- Opening a result shows an "Add to song" button; tapping it turns it into "Added" and the video appears in the form list; Save returns to the Songs list.
- Not checked on the phone: an embed-blocked video shown with its title, new artist photo credit and licence link, large picture upload, light theme, Edit Singer/Artist/Song guard with keyboard.
