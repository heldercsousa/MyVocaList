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
