# Task log — "Find videos" page

---
## Task: T2 — address evaluation service, search text with missing parts
**Plan:** `plan.md`
**Status:** To Review
**Started:** 2026-12-10
**Completed:** 2026-12-10

### Changed files:
- `Domain/ServicesInterfaces/IYouTubeAddressService.cs`
- `Services/YouTubeAddressService.cs`
- `Domain/Rules/YouTubeSearchLinkRules.cs`
- `MyVocaList/Extensions/ServiceCollectionExtensions.cs` (DI registration, called from `MauiProgram.cs`)
- `Tests/Unit/Services/YouTubeAddressServiceTests.cs`
- `Tests/Unit/Domain/YouTubeSearchLinkRulesTests.cs`
- `design.md`, `task-log.md`, `MyVocaList.sln`

### AC traceability
| AC ID | Criterion | Implementation | Tests |
|-------|-----------|----------------|-------|
| REQ-YTS-01 | Title and/or artist plus `karaoke`; `karaoke` alone | `YouTubeSearchLinkRules.BuildResultsUrl` | `BuildResultsUrl_MissingParts_UsesOnlyWhatIsSet` |
| REQ-YTS-04 | A linked or pending video shows "Added" (logic only; the bar is T3) | `YouTubeAddressService.Evaluate` | `YouTubeAddressServiceTests` (all five) |

The form button and page opening of REQ-YTS-01 are T4.

### Build notes
Red seen first: 13 failing. Tests: 2273 passed, 0 failed. Android build: 0 errors. No UI change, so no emulator check.

---
## Task: T3 — "Find videos" page, view model, platform handlers, route
**Plan:** `plan.md`
**Status:** Check build
**Started:** 2026-12-10
**Completed:** 2026-12-10

### Changed files:
- `MyVocaList/UI/Pages/Songs/YouTubeSearchPage.xaml`, `.xaml.cs`
- `MyVocaList/UI/ViewModels/YouTubeSearchViewModel.cs`
- `MyVocaList/UI/Messages/YouTubeVideoPickedMessage.cs`
- `MyVocaList/Platforms/Android/YouTubeSearchPage.Android.cs`
- `MyVocaList/Platforms/iOS/YouTubeSearchPage.iOS.cs`
- `MyVocaList/Navigation/Routes.cs`, `MyVocaList/AppShell.xaml.cs`, `MyVocaList/MauiProgram.cs`
- `Domain/Rules/YouTubeSearchLinkRules.cs`
- `Tests/Unit/ViewModels/YouTubeSearchViewModelTests.cs`
- `design.md`, `task-log.md`

### AC traceability
| AC ID | Criterion | Implementation | Tests |
|-------|-----------|----------------|-------|
| REQ-YTS-02 | Change the search and play videos with YouTube's own controls | `YouTubeSearchPage` WebView, `YouTubeSearchViewModel.Start` | `YouTubeSearchViewModelTests` (start address); playback on device |
| REQ-YTS-03 | Bar offers "Add to song"; nothing added without the tap | `IsBarVisible`, `AddCommand`, `YouTubeVideoPickedMessage` | `YouTubeSearchViewModelTests` (bar and message) |
| REQ-YTS-04 | Linked or pending video shows "Added" | `AddButtonText`, `AddedIdsRaw` | `YouTubeSearchViewModelTests` (added ids) |
| REQ-YTS-06 | Adding keeps the user on the page | `Add` only sends the message | `YouTubeSearchViewModelTests` (add); pending rows are T4 |
| REQ-YTS-07 | Back goes back inside the web page first | `OnBackButtonPressed`, Android `GoBackInWeb` | Device only; form entries are T4 |
| REQ-YTS-08 | Links leaving for the YouTube app are blocked | `YouTubeSearchLinkRules.IsLeavingAppLink`, platform handlers | `YouTubeSearchViewModelTests` (blocked links) |
| REQ-YTS-09 | Offline or load failure shows an empty state with Retry | `IsLoadFailed`, `RetryCommand`, page empty state | `YouTubeSearchViewModelTests` (offline, failure, retry) |

REQ-YTS-05 is deferred.

### Needs on-device checking (after T4 gives the page an entry point)
- The bar follows the open video, including address changes without a page load.
- Android Back inside the web page, then back to the form.
- "Open app" (`intent:`) links do nothing.
- Offline and load failure show the empty state; Retry recovers.
- Playback stops after leaving the page.
- Layout with the keyboard open (the spike saw content below the WebView hidden).
- iOS handlers are written, not verified.

### Build notes
Red seen first: 11 of 13 failing against a stub view model.
Tests: 2286 passed, 0 failed. Android build: 0 errors.
E2E: not run, the page is not reachable until T4; requires verification then.

---
## Task: T4 — song form opens "Find videos" and receives picked videos
**Plan:** `plan.md`
**Status:** Check build
**Started:** 2026-12-10
**Completed:** 2026-12-10

### Changed files:
- `MyVocaList/UI/ViewModels/SongFormViewModel.cs`
- `MyVocaList/UI/Pages/Songs/SongFormPage.xaml`
- `Domain/Rules/YouTubeSearchLinkRules.cs` (`BuildSearchText`)
- `Tests/Unit/ViewModels/SongFormViewModelYouTubeSearchTests.cs` (new)
- 15 test files: constructor takes `IMessenger`
- `design.md` (spec note)

### AC traceability
| AC | Criterion | Implementation | Test (`SongFormViewModelYouTubeSearchTests`) |
|----|-----------|----------------|------|
| REQ-YTS-01 | Always enabled; search text from the form | `LaunchYouTubeSearch`, XAML without `IsEnabled` | `LaunchYouTubeSearch_PassesTheEscapedSearchText`, `..._SearchesTheCurrentArtist` |
| REQ-YTS-03 | Only a link row is added | `OnVideoPicked`, `BufferUrlAsync` | `PickedVideo_AddsAPendingRowAndLeavesTheRestOfTheForm`, `PickedVideo_ForAnotherForm_IsIgnored` |
| REQ-YTS-04 | Linked or pending ids passed; no double row | `LaunchYouTubeSearch`, `BufferUrlAsync` | `LaunchYouTubeSearch_PassesLinkedAndPendingIds`, `PickedVideo_Twice_IsListedOnce` |
| REQ-YTS-06 | Several pending rows while the form is covered | constructor registration | `PickedVideos_WhileTheFormIsCovered_AreAllPending` |
| REQ-YTS-07 | Entries intact on return | `InitializeArtistField`, `SongTitleRaw` | `InitializeArtistField_OnReturn_KeepsTheUsersArtist`, `SongTitleQuery_AppliedAgainOnReturn_KeepsTheUsersTitle` |

### Needs on-device checking
- Button enabled on a blank form; the search text arrives readable (spaces, `&`, `/`).
- Add two videos, Back: both rows are listed, Save stores them.
- Change title, artist (also clear it) and lyrics, open search, Back: everything is as left (add and edit mode, opened from an artist's songs).
- Add mode with a blank title: whether returning moves focus to the title.
- Lyrics lookup running when the search is opened: it is cancelled when the form is covered (existing behavior).

### Build notes
Tests: 2298 passed, 0 failed (the 12 new tests failed before the change). Android: C# and XAML compile (`-t:Compile`) 0 errors; APK packaging NOT verified, it failed with "No space left on device" (C: full). Not installed on any device.
Re-read after edit: view model diff, XAML button, design note.

---
## Task: T6 — top-bar arrow leaves "Find videos" at once
**Plan:** `plan.md`
**Status:** Check build
**Started:** 2026-12-10
**Completed:** 2026-12-10

### Changed files:
- `MyVocaList/UI/Pages/Songs/YouTubeSearchPage.xaml.cs`
- `task-log.md`

### AC traceability
| AC ID | Criterion | Implementation | Tests |
|-------|-----------|----------------|-------|
| REQ-YTS-07 | The arrow returns to the form at once; Android Back walks the web page first | `Shell.SetBackButtonBehavior` Command in the constructor; `OnBackButtonPressed` unchanged | Device only (no view model or service logic) |

MAUI 10.0.110 source: the Android toolbar click runs the Command (`ShellToolbarTracker.OnClick`); `Shell.OnBackButtonPressed` runs it only under `WINDOWS || !PLATFORM`, so hardware Back still reaches the page override.

### Build notes
Android build: 0 errors. Tests: 2298 passed, 0 failed.
E2E: not run (no device install); check the arrow, its default icon, and hardware/gesture Back on the phone.

---
## Task: T7 — thumbnail and "YouTube video" for rows without details
**Plan:** `plan.md`
**Status:** Check build
**Started:** 2026-12-10
**Completed:** 2026-12-10

### Changed files:
- `Contracts/DTOs/List/SongKaraokeUrlDto.cs`
- `Services/SongKaraokeUrlService.cs`, `Services/SongService.cs`
- `MyVocaList/UI/Pages/Songs/SongFormPage.xaml`
- `Tests/Unit/ViewModels/SongFormViewModelVideoInfoTests.cs`, `Tests/Unit/Services/SongKaraokeUrlServiceTests.cs`
- `design.md`, `task-log.md`

### AC traceability
| AC ID | Criterion | Implementation | Tests |
|-------|-----------|----------------|-------|
| REQ-YTS-10 | No details: YouTube's thumbnail and "YouTube video", never the id; pending and saved, picked and pasted | `SongKaraokeUrlDto.DisplayTitle` / `DisplayThumbnailUrl`; stored thumbnail on Undo re-add in `SongKaraokeUrlService` | `PastedLink_DetailsUnavailable_PendingRowShowsDefaults`, `EditMode_LazyFillThrows_RowShowsDefaults_AndFailureIsLogged`, `AddUrlAsync_OEmbedFails_StillSavesRowWithoutTitle` |

Picked links use the same `BufferUrlAsync` row as pasted ones. Tests that asserted the superseded REQ-MSRC-14 fallback (video id, no thumbnail) were changed to REQ-YTS-10.

### Build notes
Red seen first: 3 failing. Tests: 2299 passed, 0 failed. Android build: 0 errors.
E2E: not run (no device install); check an embed-disabled video, picked and pasted, before and after Save.

---
## Task: T8 — warning when YouTube refuses the open video's details
**Plan:** `plan.md`
**Status:** Check build
**Started:** 2026-12-10
**Completed:** 2026-12-10

### Changed files:
- `Domain/ServicesInterfaces/IYouTubeOEmbedClient.cs`
- `Services/YouTubeOEmbedClient.cs`
- `MyVocaList/UI/ViewModels/YouTubeSearchViewModel.cs`
- `MyVocaList/UI/Pages/Songs/YouTubeSearchPage.xaml`
- `Tests/Unit/Services/YouTubeOEmbedClientTests.cs`
- `Tests/Unit/ViewModels/YouTubeSearchViewModelTests.cs`
- `design.md` (spec note), `task-log.md`

### AC traceability
| AC ID | Criterion | Implementation | Tests |
|-------|-----------|----------------|-------|
| REQ-YTS-05 | Warning only on HTTP 401; "Add to song" stays; none when the check cannot be made; late answer ignored; nothing stored | `IsRefusedAsync`, `YouTubeSearchViewModel.CheckEmbedAsync`, `IsEmbedRefused`, bar label | `IsRefusedAsync_TrueOnlyForUnauthorized`, `IsRefusedAsync_NetworkFailure_ReturnsFalse`, `OnAddressChanged_RefusedVideo_WarnsAndStillOffersAdd`, `OnAddressChanged_LeavingRefusedVideo_ClearsWarning`, `OnAddressChanged_LateAnswerForPreviousVideo_IsIgnored` |

### Build notes
Red seen first: 5 failing against stubs. Tests: 2307 passed, 0 failed. Android build: 0 errors.
E2E: not run (no device install). On the phone, check that a video known to refuse embedding shows the warning and a normal one does not, and the bar layout.
