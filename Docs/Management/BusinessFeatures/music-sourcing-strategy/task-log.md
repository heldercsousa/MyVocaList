# Music sourcing strategy — Task log

## Minor bugs — open

Minor bugs get no folder (REQ-SEV-03); they are tracked here until fixed. BUG-097..100 came from the YouTube-share test on the phone, 2026-12-01 (see BUG-093's task-log).

| ID | Bug | Seen in | Status |
|----|-----|---------|--------|
| BUG-097 | A video added by a share shows a meaningless code as its description and has no thumbnail, also after reopening the song. | 3.6, 3.6.2 | Fixed - phone E2E passed 2026-12-08. Save stores oEmbed title and thumbnail (`SongService.FetchVideoInfoAsync`). Test `SongServiceSaveFromFormVideoInfoTests`. |
| BUG-098 | On Save, the "Similar artist found" sheet appears although the typed or auto-filled name is identical to an existing artist (Guns N' Roses). An identical name must not trigger the sheet. | 3.3 | Fixed (`9792e487`) - phone E2E passed 2026-12-08 |
| BUG-099 | A song created from a share gets no image, although one is available. | 3.1 | 💡 Pending |
| BUG-100 | When a shared URL is already saved on the song, the "already saved" message appears far from the URL field. | 3.8 (second) | Fixed (`ebf46bd4`) - phone E2E passed 2026-12-08 |
| BUG-103 | Artist search looks offline after typing and deleting characters. The log shows HTTP 429 (Too Many Requests) from the artist source, 11 times on 2026-12-12 and never on 12-10, 12-11 or 12-13. The photo preview failed too. | Phone test A1, 2026-12-13 | 💡 Pending |
| BUG-104 | A share of a video already saved on a song, made with no song form open, opens that song's form with no message. With the form already open, the same share shows "This URL is already added." Cause not investigated. | Phone test E, 2026-12-13 | 💡 Pending |
| BUG-105 | Edit Song: with the keyboard open, the page pans up and the top bar (back, Save) goes off screen; scrolling does not bring it back. | Phone test F, 2026-12-13 | Fixed (`8634540f`) - phone check passed 2027-01-02 |

BUG-101 (stale form after Leave) is **Major**, so it has its own folder: `bugs/2026-12-02-BUG-101-song-form-keeps-stale-data-after-leave-on-the-unsaved-changes-sheet/`.

## Phone E2E results (Helder, 2026-12-08)

Passed: stale form on an unedited share, Keep editing, Leave, share from About (BUG-094, BUG-101), video title and thumbnail kept after save (BUG-097), already-added message (BUG-100), no similar-artist sheet (BUG-098), title and artist from YouTube (REQ-MSRC-25..30). BUG-095 (no write before Save) was not checked directly on the phone; it is covered by `SongServiceEditPendingUrlsIntegrationTests`.

Left open, parked by Helder (inline YouTube search comes first):
- BUG-099: a song created from a share still has no image, also after save and reopen.
- A video whose owner disabled embedding gives an empty form, no label or thumbnail, and "video unavailable" on play. Cause not investigated.
- The prefilled title can keep noise from the video title: "(CC)" and a microphone emoji.
- After Leave or from About, the title shows as an editor, not as text with the edit button (TapToEditField, revisit later).

## Manual phone tests - 2026-12-13

Artist photo, song image, inline search, videos that cannot play, share flow and unsaved changes. Groups A-D were run by hand; E and F were driven over adb (see `Docs/DevEnv/device-debug-log.md`). Nothing was saved during E and F.

| Test | Result |
|------|--------|
| A1 artist search rows | Search looks offline after characters are deleted (BUG-103). Opening an existing artist without a picture showed none until Save. The log shows the lookup does run on open; the artist tried had a song title inside its stored name, so no photo matched. |
| A2, A3, A6 | Pass |
| A4 photo and credit after Save | Pass; it may need a short delay or a second list refresh |
| A5 removed photo stays removed | The photo came back for an old artist whose stored photo had no credit, which is expected. **Retest open:** remove a newly stored, credited photo and Save; if it returns, it is a bug (REQ-WIKI-10). |
| B1 song suggestions | "Apple Music" rows shown for titles not stored locally |
| B2 photo after a pick | Nothing retrieved about 15 s after picking a video. **Open:** unclear whether a title suggestion or a video was picked. |
| B3 Save | Save needed the whole form filled first |
| C1-C9 inline search | Pass |
| D1 warning for a blocked video | Pass. Feedback: a warning is too easy to miss; refuse the video instead. |
| D2-D4 blocked video rows | Pass |
| E share that opens a New Song | Pass: title, artist and link filled. No song image (BUG-099, won't fix for shares). |
| E non-matching video while a song form is open | Pass: New Song with "Video added. Tap Save to keep it." |
| E already-saved video, form open | Pass: "This URL is already added." |
| E already-saved video, no form open | Fail (BUG-104) |
| E "Title - Artist" video | Title and artist swapped. The code follows REQ-MSRC-26, so the rule needs a spec change. |
| E title noise | An emoji and channel wording stayed in the title, so the stored song was not opened (REQ-MSRC-29). |
| E video that cannot be embedded | Empty title and artist, no warning |
| E3 share, Save, share again | Not run (needs Save) |
| F Edit Singer, Edit Artist | Pass |
| F Edit Song | Unsaved-changes sheet passes; top bar hidden with the keyboard open (BUG-105) |

## BUG-101 - stale form after Leave - To Review (2026-12-04)

### Changed files
- `Domain/ServicesInterfaces/ISharedLinkForm.cs`: new `ResetForm()`.
- `MyVocaList/UI/Services/SharedLinkInbox.cs`: after Leave the form is reset before the navigation; if the same form instance is still the open form afterwards, `LinkReceived` is raised so it takes the pending link.
- `MyVocaList/UI/ViewModels/SongFormViewModel.cs`: `ResetForm()` clears song id, title, artist (via `ClearArtist`), lyrics, links, pending buffers, paste field, leave sheet and the unsaved flag.
- Tests: `SharedLinkInboxTests` (3 new, `Receive_UnsavedChangesAndLeave_NavigatesToTarget` now expects the link to be handed to the reset form), `SongFormViewModelPendingLinkTests.ResetForm_AfterEditsAndPendingLink_LeavesACleanForm`.

### Root cause (not confirmed on the device)
The `../song-form` navigation carries no state and nothing reset the form that was left; Shell appears to reuse the page and view model instance, which kept artist and lyrics, and the link stayed queued in the inbox because a form only takes a link it is the target of. The fix works whether Shell reuses the instance or creates a new one.

### Verification evidence
- Regression tests written first; they did not compile / failed before the fix. All tests pass after (see the commit).
- Manual E2E needed on the phone: Edit "Don't Cry", share the Billie Jean video, tap Leave. Expect a clean New Song form with the shared link pending, or the stored song that matches the link.

## BUG-094 + BUG-095 — share target and edit-mode pending links — To Review (2026-12-02)

Branch `task/bug-094-095-share-target`, commits `6d656d6c` (BUG-094) and `95570030` (BUG-095), fast-forwarded into develop.

### Changed files
- `Domain/ServicesInterfaces/ISharedLinkForm.cs` (new) and `ISharedLinkInbox.cs`: the open form registers itself (`SongId`, `HasUnsavedChanges`, `ConfirmLeaveAsync`).
- `MyVocaList/UI/Services/SharedLinkInbox.cs`: every share is routed by video id; only the target form takes the link; otherwise it asks about unsaved changes, then navigates (`../` prefix when a form is open).
- `MyVocaList/UI/Pages/Songs/SongFormPage.xaml(.cs)`: unsaved-changes SfBottomSheet (Keep editing / Leave); Back = Keep editing.
- `MyVocaList/UI/ViewModels/SongFormViewModel.cs`: `HasUnsavedChanges`, `ConfirmLeaveAsync`; in edit mode a shared or pasted link is pending until Save.
- `Services/SongService.cs`: `UpdateSongCoreAsync` stores pending links in the same unit of work; skips invalid links and duplicates.
- Tests: `SharedLinkInboxTests` (11 new; old `Receive_FormListening_...` replaced), `SongFormViewModelPendingLinkTests` (new), `SongServiceEditPendingUrlsIntegrationTests` (new, real SQLite), `SongFormViewModelTests.OnAppearing_PendingSharedLink_AttachesToSong` changed to expect a pending row (REQ-MSRC-24).

### Verification evidence
- `dotnet test Tests/MyVocaList.Tests.csproj`: 2229 passed, 0 failed.
- `dotnet build MyVocaList/MyVocaList.csproj -f net10.0-android`: 0 errors.
- Not yet seen: the leave sheet on screen, the `../` route on a device, the share from About — phone E2E pending (Helder).
- The VM tests for REQ-MSRC-22 were written after the code, so they were never seen failing.

### AC traceability
| AC ID | Criterion | Implementation | Test method |
|-------|-----------|----------------|-------------|
| REQ-MSRC-19 | A share resolves its target by video id, whatever is open | `SharedLinkInbox.RouteAsync` | Covered by the REQ-MSRC-20/21/23 tests below (no own tag) |
| REQ-MSRC-20 | Only the target form takes the link | `SharedLinkInbox.IsTargetOf` | `Receive_EditFormOfMatchingSong_HandsLinkToFormWithoutNavigating`, `Receive_UntouchedAddFormAndUnknownVideo_HandsLinkToForm`, `Receive_AddFormWithInputAndUnknownVideo_AsksBeforeLeaving` |
| REQ-MSRC-21 | Another form does not get the link; the app opens the target | `SharedLinkInbox.RouteAsync` | `Receive_EditFormOfOtherSong_NavigatesToMatchingSongAndGivesFormNoLink`, `Receive_EditFormAndUnknownVideo_NavigatesToNewAddFormWithLinkPending`, `Receive_AddFormAndStoredVideo_NavigatesToMatchingSong` |
| REQ-MSRC-22 | Unsaved changes: ask Keep editing / Leave | `SongFormViewModel.ConfirmLeaveAsync`, `SongFormPage` sheet | `Receive_UnsavedChangesAndKeepEditing_StaysAndDropsLink`, `Receive_UnsavedChangesAndLeave_NavigatesToTarget`, `Receive_NoUnsavedChanges_DoesNotAsk`, `HasUnsavedChanges_FreshlyHydratedEditForm_IsFalse`, `HasUnsavedChanges_AfterTitleEdit_IsTrue`, `ConfirmLeaveAsync_ResolvesWithTheUsersChoice` |
| REQ-MSRC-23 | No song form open: navigate as from the Songs list | `SharedLinkInbox.RouteAsync` | `Receive_NoSongFormOpen_NavigatesLikeFromSongsList`, `Receive_FormUnregistered_NavigatesWithoutDotDot` |
| REQ-MSRC-24 | Edit mode: the link is pending until Save | `SongFormViewModel`, `SongService.UpdateSongCoreAsync` | `SharedLink_EditMode_DoesNotWriteToDatabase`, `SharedLink_EditMode_ShowsPendingRowAndMarksFormUnsaved`, `SharedLink_EditMode_SameLinkTwiceIsAddedOnce`, `SaveFromFormAsync_EditMode_PersistsPendingUrlsSkippingDuplicatesAndInvalid` |

### Open points for Helder
- Image changes do not mark the form dirty, so the sheet is not shown for them.
- Removing a stored URL in edit mode is still immediate (not pending).
- Pending links saved in edit mode get no oEmbed title or thumbnail (related to BUG-097).
- `AddFromPasteAsync`'s `ct` parameter is now unused.
- Flaky test seen once: `SongFormViewModelFrozenArtistTests.EditMode_LocalOnlySongAfterLoad_ArtistBecomesEditableAndNotifies`.

---
## Task: Shared video - title and artist from YouTube, same title+artist opens the stored song (REQ-MSRC-25..30)
**Plan:** `changes/2026-12-02-shared-video-title-and-artist-read-from-youtube-and-a-stored-song-with-the-same-title-and-artist-is-opened/README.md`
**Status:** To Review
**Started:** 2026-12-04
**Completed:** 2026-12-04

### Changed files:
- `Services/SharedVideoService.cs`
- `Contracts/DTOs/SharedVideoDtos.cs` (`SharedVideoTarget.LinkAttached`, default true; needed by REQ-MSRC-29)
- `MyVocaList/UI/Services/SharedLinkInbox.cs`
- `Tests/Unit/Services/SharedVideoServiceTests.cs`
- `Tests/Unit/Services/SharedLinkInboxTests.cs`

### AC matrix
| AC | Implementation | Test |
|----|----------------|------|
| REQ-MSRC-25 | `PrefillAsync` uses oEmbed only | `PrefillAsync_OEmbedFails_ReturnsNull`, `PrefillAsync_NeverCallsAProvider` |
| REQ-MSRC-26 | `ParseTitleAndArtist` | `PrefillAsync_TopicChannel_...`, `PrefillAsync_NotInferable_ArtistBlankAndChannelNotUsed` |
| REQ-MSRC-27 | `KaraokeTitleRules.Clean` | `PrefillAsync_TitleIsCleaned`, `PrefillAsync_OnlyNoise_EmptyTitle` |
| REQ-MSRC-28 | both examples | `PrefillAsync_ArtistDashTitle_...`, `PrefillAsync_TopicChannel_...` |
| REQ-MSRC-29 | `ResolveTargetAsync` -> `FindByTitleAndArtistNamesAsync` (collated); `RouteAsync` keeps the link pending | `ResolveTargetAsync_SameTitleAndArtistStored_...`, `ResolveTargetAsync_NoSameTitleAndArtist_AddMode`, `Receive_SameTitleAndArtistSong_...` |
| REQ-MSRC-30 | MusicBrainz provider dependency removed from the service | `PrefillAsync_NeverCallsAProvider` |

### Follow-up (lock fix)
Red proof: with SharedVideoService, SharedLinkInbox and SharedVideoDtos reverted to af9dff28^, the new tests fail to compile (no `LinkAttached`, constructor without the new shape), so they cannot pass. The lock was a real defect: `ApplyRemotePick` locked title and artist for the YouTube match. Fix in `SongFormViewModel.PrefillFromVideoAsync`: a non-remote match with no external id and no local id sets `SongTitle` and `ArtistSearchText` as plain text (no lock, no artist id). Test `SharedLink_AddMode_YouTubeMatch_FillsTextWithoutLocksOrIdentity` failed before, passes after. Edit form: `SongFormPage.OnAppearing` calls `ApplyPendingSharedLinkAsync` for every mode. Repository match uses `CollationConstants.Default`. Phone E2E still needed.

### Build notes
Build: passed | Tests: 2231 passed, 0 failed | Code commit: af9dff28

---
## Task: BUG-097/BUG-101 regression on the phone (2026-12-05) - unedited edit form replaced by a share of another song
**Status:** To Review (phone E2E needed)
**Branch:** task/bug-097-101-reset-regression

Root cause (confirmed by the new red tests, not by the device): `SharedLinkInbox.RouteAsync` reset the replaced form and delivered the link only when the form had unsaved changes (`leftWithChanges`). An unedited edit form skipped both, so Shell reused the page/VM with stale state. `ResetForm` also left image refs, mbid, stored flags and title state behind and did not stop a load still in flight.

Fix: any open form that is replaced (non-matching target) is reset before navigation and notified after it, regardless of its registration; `ResetForm` is complete and bumps a load generation so a stale load drops its result; `KaraokeUrls` is cleared in place. Serilog Information logs: inbox route decision, ResetForm enter/exit, SongId change, page OnAppearing/OnDisappearing (page + VM hash codes).

Existing tests changed on purpose (behavior changed): three `SharedLinkInboxTests` (`EditFormOfOtherSong`, `EditFormAndUnknownVideo`, `AddFormAndStoredVideo`) now expect the replaced form to be notified (1) instead of 0; `SongFormViewModelVideoInfoTests.EditMode_LazyFillThrows...` now waits for the Warning log, since the new Information log satisfied its old "any log" wait.

### Changed files:
- `MyVocaList/UI/Services/SharedLinkInbox.cs`
- `MyVocaList/UI/ViewModels/SongFormViewModel.cs`
- `MyVocaList/UI/Pages/Songs/SongFormPage.xaml.cs`
- `Tests/Unit/Services/SharedLinkInboxTests.cs`
- `Tests/Unit/ViewModels/SongFormViewModelVideoInfoTests.cs`
- `Tests/Unit/ViewModels/SongFormViewModelResetRegressionTests.cs`

### Build notes
Tests: 2249 passed, 0 failed. Null oEmbed info: prefill returns null, link stays attached, title blank (test added).
