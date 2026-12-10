# Drop MusicBrainz, One Song Image Source Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Remove every MusicBrainz and Cover Art Archive request, use Wikidata and Wikimedia Commons for artist suggestions and artist photos, and show one image order (upload, artist picture, placeholder) for songs.

**Architecture:** A Wikidata search service and a pure matching rule feed artist suggestions and the artist profile service. A singleton queue runs the photo lookup in its own DI scope, so Save never waits. Removals go consumers-first so every commit builds; additions follow Domain, Infra, Services, UI.

**Tech Stack:** .NET MAUI (net10.0), CommunityToolkit.Mvvm 8.x, EF Core SQLite 10.0.0, xUnit, Moq.

**Spec:** `requirements.md`, `design.md`, `findings.md` in this folder. Task status: `tasks.md`.

## Global Constraints

- "Music act" = a Wikidata search result whose English description contains one of: `band, singer, musician, group, duo, trio, quartet, rapper, songwriter, composer, orchestra, ensemble`, and none of: `album, discography, song, single` (whole words).
- "Automatic match" = the first music act, in Wikidata's order, whose label or matched alias equals the artist name ignoring case (ordinal ignore case).
- Search `language=en`, then `pt` only when `en` returns no music act; `uselang=en`.
- Provider name: `Wikidata`. No licence information means no photo.
- No HTTP inside a unit-of-work scope. Artist `ExternalId` stays unique.
- `AutocompleteField`, `ImagePickerField` and `TapToEditField` are not changed.
- Services return tuples for expected failures. UI text in English. No native dialogs.
- XAML: one file, build, fix, then the next.
- Tests carry `// [AC] REQ-WIKI-xx: <criterion>`. Repository and migration tests use real SQLite.
- Every `.cs`/`.xaml` edit happens in a worktree on a task branch. `feat:`/`refactor:` commits carry `Item: drop-musicbrainz-and-use-one-consistent-song-image-source`.
- The branch is not releasable until Task 16.

## Review Focus

| Failure mode | Test (owning task) |
|---|---|
| A background lookup started inside a unit of work inherits the ambient scope (`AsyncLocal` in `Infra/UnitOfWork/UnitOfWork.cs`) and uses a disposed DbContext | `Enqueue_InsideUnitOfWork_LookupUsesItsOwnScope` (10) |
| EF `DropColumn` rebuilds `Songs` and silently drops the FTS triggers | `Up_KeepsSongSearchTriggers` (7) |
| Picture uploaded or artist deleted while the lookup is downloading | `LookupAndAdopt_UploadedDuringDownload_KeepsUpload`, `LookupAndAdopt_ArtistDeletedDuringDownload_WritesNothing` (9) |
| Preview answer arrives after the artist was cleared or changed | `Preview_LateAnswerForPreviousArtist_Ignored` (13) |
| Queue missing or throwing turns a successful Save into a failure | `SaveFromForm_EnqueueThrows_StillSaved` (11) |

## Spec gaps (waiting for Helder; do not decide)

Each affected step keeps current behavior until answered.

| Gap | Question | Affects |
|---|---|---|
| G1 | Artist renamed in edit mode: keep or clear the stored Wikidata ID and the declined flag? (Code keeps the ID.) | 8 |
| G2 | Artist page add mode, "typed": preview on blur or while typing? (Plan: blur and pick.) | 12 |
| G3 | A previewed photo cannot be removed before Save, then is adopted. Intended? | 12, 14 |
| G4 | Description-only automatic match on an artist that already has a picture: store the ID? (Plan: no.) | 9, 12 |
| G5 | Artist preset on the song page by navigation: does it count as "set" for a preview? (Plan: no.) | 13 |
| G6 | Songs already storing iTunes or Cover Art URLs in `ImageUrl`: REQ-WIKI-11 says upload else artist, REQ-WIKI-03 says pictures are kept. (Plan: kept and shown.) | 6, 7 |
| G7 | Photos adopted earlier have no credit, so removing one cannot be told from removing an upload; it will be fetched again. Acceptable? | 8 |

## REQ to task

| REQ-WIKI | Tasks |
|---|---|
| 01 | 3, 4, 5, 6, 16 |
| 02 | 4 |
| 03 | 7 |
| 04 | 1, 2, 3, 12 |
| 05 | 6, 12 |
| 06 | 9 |
| 07 | 9, 10, 11, 12 |
| 08 | 7, 8, 9 |
| 09 | 1, 9, 12 |
| 10 | 7, 8, 9 |
| 11 | 6 |
| 12 | 5 |
| 13 | 9, 12, 13 |
| 14 | 12, 13, 14, 15 |
| 15 | 5 |

## Tests deleted or rewritten

| Test(s) | Action | Why | Task |
|---|---|---|---|
| `MusicBrainzProviderTests` (file) | Delete; `BuildUserAgent` cases move to `UserAgentBuilderTests` | Provider removed (01) | 2, 3 |
| `MusicBrainzRegistrationTests` | Replace with `WikidataRegistrationTests` | 01 | 3 |
| `MusicBrainzSuggestionServiceTests`: `SearchNameRemoteAsync_*` (2) | Rewrite against `IWikidataArtistSearch`; the iTunes title tests stay | 04 | 3 |
| `ArtistSuggestionServiceTests`, `ArtistSuggestionServiceImageTests`, `ArtistSuggestionThresholdTests` | Rewrite setup (new constructor dependency) | 04 | 3 |
| `ArtistProfileServiceTests`: discography test; full-chain test | Delete; rewrite | 02 | 4 |
| `ArtistProfileServiceTests`: remaining `GetAsync_*` / `AdoptPhotoIfMissingAsync_*` | Re-express on the new methods, then delete old ones | 01, 07 | 9, 16 |
| `ArtistFormViewModelTests`: `LoadProfileAsync_FullProfile_...` | Drop discography asserts | 02 | 4 |
| `ArtistFormViewModelTests`: initials placeholder; adopt-on-open | Delete (REQ-MSRC-08 replaced); rewrite on queue | 07, 14 | 12, 14 |
| `ArtistFormViewModelImageTests`: `Save_AfterMusicBrainzPick_...` | Rewrite as Wikidata pick | 05 | 12 |
| `ArtistFormViewModelImageTests`: picked-picture tests (`Save_ReleasedDeezerName*`) | Delete or rewrite | Add-mode picture of REQ-PIC-35/37 replaced (13) | 12 |
| `SongSuggestionITunesTests`: `ResolveMusicBrainzIdsAsync_*` | Delete | REQ-ITS-11 replaced | 5 |
| `SongSuggestionServiceImageTests`: `RemoteTitleOption*` (2); `SongFormViewModelImageTests.TitleOption_RemoteRowWithoutCover_...` | Rewrite: no image | 12 | 5 |
| `SongImageResolverTests`: `CoverArtUrl_*`, album-before-artist | Delete; rewrite as song, artist, none | 01, 11 | 6 |
| `SongListItemProjectionTests`: 4 album-cover tests; `SongListItemDtoTests` priority | Rewrite: artist picture | 11 | 6 |
| `SongServiceSaveFromFormImageRealStackTests`: 2 `ReleaseMbid` tests | Delete | Column removed | 6 |
| `SongSuggestionServiceDurationTests.SearchTitleRemoteAsync_RemoteRow_CarriesArtistExternalId` | Delete | Field removed | 6 |
| `SongFormViewModelSharedPrefillTests`: 2 MusicBrainz ID tests; `SongFormViewModelPictureTests` album-cover display test | Delete; rewrite | 01, 11 | 6 |
| `SongServiceSaveFromFormArtistProfileTests`: 3 MBID tests | Delete | REQ-MSRC-13 replaced | 6 |
| Same file: remaining 4 | Rewrite on the queue | 07 | 11 |

Other test files that mention `MusicBrainz` only as a string stay. Fix compile errors in them within the task that causes them.

Each task's commit step: `dotnet build` (0 errors), `dotnet test Tests/MyVocaList.Tests.csproj` (all pass), then `/sln-commit`.

---

### Task 1: Music act rule

**Files:** Create `Domain/Rules/MusicActRules.cs`, `Contracts/DTOs/WikidataArtist.cs`, `Domain/ServicesInterfaces/IWikidataArtistSearch.cs`; Modify `Domain/Constants/ProviderNames.cs`; Test `Tests/Unit/Domain/MusicActRulesTests.cs`

**Interfaces — Produces:**
- `record WikidataArtist(string Id, string Label, string? Description, string? MatchedAlias)`
- `static bool MusicActRules.IsMusicAct(string? description)`
- `static WikidataArtist? MusicActRules.AutomaticMatch(string name, IReadOnlyList<WikidataArtist> candidates)`
- `Task<IReadOnlyList<WikidataArtist>> IWikidataArtistSearch.SearchMusicActsAsync(string name, CancellationToken ct = default)` — music acts only, Wikidata order; throws on transport or JSON errors
- `ProviderNames.Wikidata = "Wikidata"`

- [ ] Write failing tests: `IsMusicAct_MusicWord_True` (every listed word), `IsMusicAct_ExcludedWord_False` ("album by the band X"), `IsMusicAct_PartOfWord_False` ("groupie", "bandit"), `IsMusicAct_NullOrEmpty_False`, `AutomaticMatch_LabelIgnoringCase_ReturnsFirstInOrder`, `AutomaticMatch_MatchedAlias_Returns`, `AutomaticMatch_NoEqualName_Null`, `AutomaticMatch_SkipsNonMusicAct`
- [ ] Run `dotnet test --filter MusicActRulesTests`; expected: compile failure
- [ ] Implement; run again; expected: pass
- [ ] Commit `feat: music act matching rule`

### Task 2: Wikidata artist search

**Files:** Create `Services/WikidataArtistSearch.cs`, `Services/UserAgentBuilder.cs`; Modify `MyVocaList/Extensions/ServiceCollectionExtensions.cs`, `Services/MusicBrainzProvider.cs` (remove `BuildUserAgent`); Test `Tests/Unit/Services/WikidataArtistSearchTests.cs`, `UserAgentBuilderTests.cs`

**Interfaces — Consumes:** Task 1. **Produces:** `static string UserAgentBuilder.Build(string version, string? contact)`; `WikidataArtistSearch : IWikidataArtistSearch`

- Request: `action=wbsearchentities&type=item&format=json&language={en|pt}&uselang=en&limit=10&search={escaped name}` on `https://www.wikidata.org/w/api.php`.
- Response: `search[]` with `id`, `label`, `description`, `match.type`, `match.text`. `MatchedAlias` = `match.text` when `match.type == "alias"`. The `alias` value was not observed live: capture one real alias response (e.g. a public artist nickname) as the test fixture before implementing; if it differs, stop and report.
- DI: `AddHttpClient<WikidataArtistSearch>` (User-Agent, `Timeout` = `SearchConstants.PlaceLookupTimeoutMilliseconds`), then `AddScoped<IWikidataArtistSearch>(sp => sp.GetRequiredService<WikidataArtistSearch>())` (BUG-082 rule).

- [ ] Write failing tests with a stub `HttpMessageHandler`: `Search_EnHasMusicAct_NoPtRequest`, `Search_EnHasNone_QueriesPt`, `Search_FiltersNonMusicActs_KeepsOrder`, `Search_AliasMatch_SetsMatchedAlias`, `Search_HttpError_Throws`; move the `BuildUserAgent` cases
- [ ] Run; expected: fail
- [ ] Implement; run; expected: pass
- [ ] Commit `feat: Wikidata artist search`

### Task 3: Artist suggestions from Wikidata; delete the MusicBrainz provider

Depends on Tasks 2 and 5.

**Files:** Modify `Services/ArtistSuggestionService.cs`, `Contracts/DTOs/Suggestions/ArtistSuggestionDto.cs`, `MyVocaList/Extensions/ServiceCollectionExtensions.cs`; Delete `Services/MusicBrainzProvider.cs`; Test per the table above

**Interfaces — Produces:** `ArtistSuggestionDto(..., string? ImageUrl = null, string? Description = null)`; constructor takes `IWikidataArtistSearch` instead of `IEnumerable<IMusicMetadataProvider>`

- Keep minimum length, timeout, `Offline`/`Unavailable`/`Ok`, `MaxSearchResults`.
- Remote row: `ExternalId` = Wikidata ID, `ExternalProvider` = `Wikidata`, no image.
- Drop rows whose collated name is in the library, and rows where `GetByExternalIdAsync(id, "Wikidata")` finds an artist.
- Keep `MusicBrainzRateLimiter` registered (the profile service uses it until Task 16).

- [ ] Write failing tests: `SearchNameRemote_Wikidata_ReturnsActsWithIdAndDescription`, `_NameInLibrary_NotRepeated`, `_IdInLibrary_NotRepeated`, `_SearchThrows_Unavailable`, `_Offline_NoRequest`; `AddAppServices_RegistersNoMusicBrainzProvider`
- [ ] Run; expected: fail
- [ ] Implement; delete provider, its DI lines and tests; run; expected: pass
- [ ] Commit `feat: Wikidata artist suggestions`

### Task 4: Remove the releases list

**Files:** Modify `MyVocaList/UI/Pages/Artists/ArtistFormPage.xaml`, `MyVocaList/UI/ViewModels/ArtistFormViewModel.cs`, `Contracts/DTOs/ArtistProfileDto.cs`, `Services/ArtistProfileService.cs`; Test the two existing test files

**Interfaces — Produces:** `ArtistProfileDto(string? ImageUrl, string? ImageCredit, string? ImageLicenseUrl, string? Description)`; `ReleaseGroupDto` deleted

- [ ] Rewrite the full-chain test as `GetAsync_FullChain_ReturnsUrlCreditDescription` and assert no release-group request is sent; run; expected: fail
- [ ] XAML: remove the Discography list and any unused `xmlns`; build
- [ ] Remove the ViewModel properties, then the DTO field and `ReadDiscography` plus its request
- [ ] Run; expected: pass. Commit `refactor: remove artist releases list`

### Task 5: Remove the post-pick ID lookup and iTunes art

**Files:** Modify `Services/ISongSuggestionService.cs`, `Services/SongSuggestionService.cs`, `MyVocaList/UI/ViewModels/SongFormViewModel.cs`; Test per the table

- Delete `ResolveMusicBrainzIdsAsync`, `StartMusicBrainzIdLookup`, `_musicBrainzIdLookupCts` (keep `_remotePickSerial` if still used elsewhere).
- Remote title rows carry `ImageUrl = null`, `ArtistImageUrl = null`. Delete the `isITunesRow` fallback branch in `ApplyRemotePick`.
- YouTube video rows are not touched (REQ-WIKI-15).

- [ ] Write failing tests: `SearchTitleRemoteAsync_ITunesRow_HasNoImage` (`[AC] REQ-WIKI-12`), `TitleOption_RemoteRow_ShowsPlaceholderAndAppleMusicLabel`; run; expected: fail
- [ ] Implement; run all tests, including the existing video thumbnail tests (15); expected: pass
- [ ] Commit `refactor: no iTunes art, no post-pick ID lookup`

### Task 6: Remove release and artist IDs from the save flow

Depends on Tasks 3 and 5. Over 5 files because it is one compile unit.

**Files:** Modify `Contracts/DTOs/Suggestions/SongImageResolver.cs`, `SongSuggestionDto.cs`, `Contracts/DTOs/List/SongListItemDto.cs`, `Contracts/DTOs/MusicSearchResultDto.cs`, `Domain/Resolution/SongFormSaveRequest.cs`, `Services/SongService.cs`, `Services/SongSuggestionService.cs`, `MyVocaList/UI/ViewModels/SongFormViewModel.cs`, `Infra/Repository/SongRepository.cs`, `Infra/Repository/CatalogRepository.cs`

**Interfaces — Produces:** `static string? SongImageResolver.Resolve(string? songImage, string? artistImage)`; `SongFormSaveRequest` without `ArtistExternalId`, `ReleaseMbid`

- `SongService`: new artists are created with no external ID; `AdoptNewArtistPhotoAsync` call stays compiling with a null ID until Task 11.
- Keep `SongFormSaveRequest.ArtistImageUrl` and the REQ-ART-16 fill path unchanged.

- [ ] Write failing tests: `Resolve_SongThenArtistThenNull` (`[AC] REQ-WIKI-11`), `GetPagedAsync_NoSongPicture_UsesArtistPicture` (list, search, prefix, by-artist paths, real SQLite), `SuggestionRow_LocalSong_UsesArtistPicture`; run; expected: fail
- [ ] Implement; run; expected: pass. Commit `refactor: song image is upload then artist`

### Task 7: Migration (sequential-only files)

**Files:** Modify `Domain/Entity/Artist.cs`, `Domain/Entity/Song.cs`, `Infra/EntityEFConfig/ArtistConfiguration.cs`, `SongConfiguration.cs`; Create `Infra/Migrations/*_ArtistPhotoCreditAndDropMusicBrainz.cs` (+ snapshot); Test `Tests/Integration/Migrations/ArtistPhotoCreditAndDropMusicBrainzTests.cs`

**Interfaces — Produces:** `Artist.PhotoCredit` (string?), `Artist.PhotoLicenseUrl` (string?), `Artist.PhotoDeclined` (bool, default false)

- `Up`: `AddColumn` x3; then `ALTER TABLE "Songs" DROP COLUMN "ReleaseMbid";` through `migrationBuilder.Sql`. Replace the generated `DropColumn`: EF SQLite rebuilds the table and loses the triggers (precedent: `20261120031836_RemoveSongVersionAndFeaturedArtists`).
- `Up` data: set `ExternalProvider` and `ExternalId` to NULL where `lower(ExternalProvider) = 'musicbrainz'`, on `Songs` and `Artists`. `Down` restores no data.

- [ ] Write failing tests (pattern of `ClearDeezerProvenanceTests`): `Up_ClearsMusicBrainzIdentity_KeepsRowsNamesLinksPictures` (`[AC] REQ-WIKI-03`; row IDs and counts equal), `Up_LeavesOtherProviders`, `Up_DropsReleaseMbid`, `Up_KeepsSongSearchTriggers` (insert and rename after migrating are searchable), `Up_AddsPhotoColumnsWithDefaults`
- [ ] Run; expected: fail
- [ ] `dotnet ef migrations add ArtistPhotoCreditAndDropMusicBrainz`, edit as above; run; expected: pass; `dotnet ef migrations has-pending-model-changes` reports none
- [ ] Commit `feat: artist photo credit columns, clear MusicBrainz data`

### Task 8: Picture changes clear the credit

**Files:** Modify `Services/ArtistService.cs`; Test `Tests/Unit/Services/ArtistServiceTests.cs`

`SetArtistImageAsync`, only when the reference changes: if the new value is null and `PhotoCredit` is not null, set `PhotoDeclined = true`; clear `PhotoCredit` and `PhotoLicenseUrl`. Same reference: change nothing. G1 and G7 apply.

- [ ] Failing tests: `SetArtistImage_Upload_ClearsCredit`, `SetArtistImage_RemoveAutomaticPhoto_ClearsCreditAndDeclines` (`[AC] REQ-WIKI-10`), `SetArtistImage_RemoveUpload_NotDeclined`, `SetArtistImage_SameReference_KeepsCredit`, `SetArtistImage_UploadAfterDecline_Saved`
- [ ] Run (fail), implement, run (pass), commit `feat: clear photo credit on picture change`

### Task 9: Profile, lookup and preview

**Files:** Modify `Services/ArtistProfileService.cs`, `Domain/ServicesInterfaces/IArtistProfileService.cs`, `Contracts/DTOs/ArtistProfileDto.cs`, `MyVocaList/Extensions/ServiceCollectionExtensions.cs` (client `Timeout`); Create `Contracts/DTOs/ArtistPictureDto.cs`; Test `ArtistProfileServiceTests.cs`

**Interfaces — Consumes:** Tasks 1, 2, 7. **Produces:**
- `ArtistProfileDto(ImageUrl, ImageCredit, ImageLicenseUrl, Description, string? WikidataId)`
- `Task<ArtistProfileDto?> GetProfileAsync(string? wikidataId, string name, CancellationToken ct = default)` — null = lookup failed; no match = all-null DTO
- `Task<(bool success, string message, string? imageReference)> LookupAndAdoptAsync(int artistId, CancellationToken ct = default)` — `success` false only when the lookup failed
- `Task<ArtistPictureDto?> PreviewAsync(int? artistId, string? name, string? wikidataId, CancellationToken ct = default)`
- `record ArtistPictureDto(string ImageReference, string? Credit, string? LicenseUrl)`

Behavior:
- `GetProfileAsync`: use the ID, else `AutomaticMatch(name, SearchMusicActsAsync(name))`; then the existing `wbgetentities` and Commons `imageinfo` code. Old `GetAsync`/`AdoptPhotoIfMissingAsync` stay until Task 16.
- `LookupAndAdoptAsync`: read scope (artist exists, picture blank, not declined); HTTP, download and `IImageStore.ImportAsync` outside any scope; one write scope that re-reads the artist:
  1. gone: write nothing;
  2. ID came from the name match and the name changed: write nothing;
  3. ID used by another artist (`GetByExternalIdAsync`): no ID, no photo;
  4. set `ExternalId`/`ExternalProvider = Wikidata` only when both are blank (also when no photo exists);
  5. picture present or declined meanwhile: leave the picture;
  6. else set `ImageUrl`, `PhotoCredit`, `PhotoLicenseUrl`.
- A stored ID counts only when the provider is `Wikidata`. Orphaned imports are swept by `ImageMaintenanceService`.
- `PreviewAsync` (writes nothing): local artist by ID, else `GetByNameAsync`; has picture: return it with its credit, no HTTP; declined: null; else `GetProfileAsync(local ID ?? wikidataId, name)`; null when the matched ID belongs to a different artist.

- [ ] Failing tests: `GetProfile_StoredId_NoSearch`, `GetProfile_NoId_UsesAutomaticMatch`, `GetProfile_NoLicence_NoPhoto` (06), `LookupAndAdopt_Found_StoresPictureCreditLinkAndId` (08), `_IdUsedByOtherArtist_NoIdNoPhoto` (09), `_HasPicture_NoRequest`, `_Declined_NoRequest` (10), `_NoPhoto_StillStoresId`, `_UploadedDuringDownload_KeepsUpload`, `_ArtistDeletedDuringDownload_WritesNothing`, `_NetworkFails_ReturnsFalse`, `_NoHttpInsideUnitOfWork`, `Preview_LocalPicture_NoRequest`, `Preview_WritesNothing`, `Preview_IdOwnedByOther_Null`
- [ ] Run (fail), implement, run (pass), commit `feat: Wikidata artist photo lookup and preview`

### Task 10: Background lookup queue

**Files:** Create `Domain/ServicesInterfaces/IArtistPhotoLookupQueue.cs`, `Services/ArtistPhotoLookupQueue.cs`; Modify `MyVocaList/Extensions/ServiceCollectionExtensions.cs`; Test `Tests/Unit/Services/ArtistPhotoLookupQueueTests.cs`

**Interfaces — Produces** (singleton; constructor `IServiceScopeFactory`, `ILogger<ArtistPhotoLookupQueue>`):
- `void Enqueue(int artistId)` — returns at once, never throws
- `Task<(bool success, string message, string? imageReference)> RunAsync(int artistId, CancellationToken ct = default)`

How it runs safely:
- **Scope lifetime:** each lookup does `await using var scope = factory.CreateAsyncScope()`, resolves `IArtistProfileService` from it and holds it until the lookup ends. Nothing is captured from the caller's page or request scope.
- **Ambient unit of work:** start with `Task.Run` inside `using (ExecutionContext.SuppressFlow())`, wrapping only the synchronous `Task.Run` call.
- **Exceptions:** catch all inside the task, log a warning, return `(false, message, null)`. No unobserved task.
- **Concurrent lookups:** `ConcurrentDictionary<int, Lazy<Task<...>>>`, one running lookup per artist; later callers get the same task; remove that exact entry in `finally`.
- **Cancellation:** the lookup uses `CancellationToken.None` (bounded by `HttpClient.Timeout`); a waiter uses `task.WaitAsync(ct)`, so leaving a page does not cancel it.
- **Deleted or uploaded meanwhile:** the write-scope re-check of Task 9. The unique index is the backstop when two artists resolve to one ID; that failure is logged.
- **App closed mid-lookup:** lost; the artist page retries on open.

- [ ] Failing tests (real `ServiceCollection`, fake profile service gated by a `TaskCompletionSource`): `Enqueue_ReturnsBeforeLookupFinishes` (07), `Enqueue_InsideUnitOfWork_LookupUsesItsOwnScope` (use `UnitOfWorkTestHost`), `Run_TwiceSameArtist_OneLookup`, `Run_AfterCompletion_RunsAgain`, `Run_ServiceThrows_ReturnsFalse`, `Run_WaiterCancelled_LookupCompletes`
- [ ] Run (fail), implement and register `AddSingleton`, run (pass), commit `feat: artist photo lookup queue`

### Task 11: Song Save enqueues the lookup

**Files:** Modify `Services/SongService.cs`; Test `Tests/Unit/Services/SongServiceSaveFromFormArtistProfileTests.cs`

- Replace `AdoptNewArtistPhotoAsync` with an enqueue after the successful commit, outside the write scope.
- Resolve with `_uow.ExecuteReadAsync(sp => sp.GetService<IArtistPhotoLookupQueue>())`; tolerate null; wrap in the allowed log-and-continue pattern. No constructor change.
- Add mode: always the song's artist. Edit mode: only when the artist ID differs from the one read before the write, or the artist was created.

- [ ] Failing tests (`[AC] REQ-WIKI-07`): `SaveFromForm_NewArtist_Enqueues`, `_ExistingArtistOnNewSong_Enqueues`, `_EditChangesArtist_Enqueues`, `_EditSameArtist_DoesNotEnqueue`, `_Failed_DoesNotEnqueue`, `_EnqueueThrows_StillSaved`
- [ ] Run (fail), implement, run (pass), commit `feat: look up artist photo after song save`

### Task 12: Artist form ViewModel

**Files:** Modify `MyVocaList/UI/ViewModels/ArtistFormViewModel.cs`; Test the two ArtistFormViewModel test files

**Interfaces — Consumes:** Tasks 3, 9, 10. **Produces:** `FormDisplayImageSource`, `FormDisplayThumbnailSource`, `PhotoCreditText`, `PhotoLicenseUrl`, `HasPhotoCredit`, `HasPhotoLicenseUrl`

- Suggestion supporting text: `Wikidata · {description}` (label only when there is no description).
- Pass the picked ID to `CreateArtistAsync` only when `ArtistName.Trim()` equals the picked name.
- Add Save: after create and image, `Enqueue(artist.Id)`.
- Edit open: no picture: `RunAsync` (false: show `ProfileUnavailableMessage`), then reload picture and credit. Description: `GetProfileAsync(stored Wikidata ID, name)` for every artist; show the message once at most.
- Add-mode preview on pick and name blur (G2): `PreviewAsync(null, name, pickedId)`; a serial counter drops late answers; the preview is never part of `FormImageReference`. It replaces the picked-picture flow (`_pendingImageUrl`).
- Credit shows only while the displayed picture is a Commons one (not an upload or placeholder).
- Leave the old profile image properties for Task 14, which removes their XAML first.

- [ ] Failing tests: `SupportingText_Wikidata` (04), `Save_PickedNameUnchanged_StoresWikidataId`, `Save_NameChanged_StoresNoId` (05), `Save_Add_Enqueues`, `Open_NoPicture_RunsLookupAndShowsPhoto`, `Open_LookupFails_ShowsMessage` (07), `Open_Description_UsesStoredId` (09), `Preview_Pick_ShowsPhotoNotSaved`, `Preview_LateAnswer_Ignored`, `Preview_UploadWins` (13), `Credit_CommonsShown_UploadHidden` (14)
- [ ] Run (fail), implement, run (pass), commit `feat: artist page Wikidata photo and preview`

### Task 13: Song form ViewModel

**Files:** Modify `MyVocaList/UI/ViewModels/SongFormViewModel.cs`; Test `Tests/Unit/ViewModels/SongFormViewModelPictureTests.cs`

**Interfaces — Consumes:** `PreviewAsync`. **Produces:** `PhotoCreditText`, `PhotoLicenseUrl`, `HasPhotoCredit`, `HasPhotoLicenseUrl`; `Task LoadArtistPreviewAsync(int? artistId, string? name)`

- The ViewModel needs `IArtistProfileService`: update every test constructor call, including `SongSuggestionTitleSearchRealStackTests`.
- Triggers: `SelectArtist`, `ApplyRemotePick`, `OnArtistBlurredWithoutSelection`, `PrefillFromVideoAsync`. `ClearArtist` and form reset clear the preview and bump the serial. Any artist change drops the previous artist fallback at once.
- Edit open: stored artist picture and `OriginalArtist.PhotoCredit`; no lookup. G5 applies.
- Display: `Resolve(FormImageReference, preview ?? fallback)`. Preview is never saved.

- [ ] Failing tests: `Preview_Picked_Shows`, `Preview_TypedThenBlur_Shows`, `Preview_Shared_Shows`, `Preview_UploadWins`, `Preview_NotInSaveRequest`, `Preview_LateAnswerForPreviousArtist_Ignored` (13), `Credit_ArtistCommonsPicture_Shown`, `Credit_SongPictureOrPlaceholder_Hidden` (14)
- [ ] Run (fail), implement, run (pass), commit `feat: artist photo preview on song page`

### Task 14: Artist page credit

**Files:** Modify `MyVocaList/UI/Pages/Artists/ArtistFormPage.xaml`, `ArtistFormPage.xaml.cs`, then `ArtistFormViewModel.cs`

- Bind the picker `ImageSource`/`ThumbnailSource` to the display properties; `HasImage` stays on `HasFormImage`.
- Below the picker: credit `Label` and a tappable "View license" `Label` (`TapGestureRecognizer`; code-behind `Launcher.OpenAsync`, as in `UpdateAvailableBottomSheet.xaml.cs`).
- Remove the old profile image and initials block (the description stays), build, then remove the unused ViewModel properties and their tests.

- [ ] Edit XAML, build 0 errors
- [ ] Remove properties, build, run tests, commit `feat: photo credit on artist page`

### Task 15: Song page credit

**Files:** Modify `MyVocaList/UI/Pages/Songs/SongFormPage.xaml`, `SongFormPage.xaml.cs`

Same two labels below the `ImagePickerField`.

- [ ] Edit XAML, build 0 errors, commit `feat: photo credit on song page`

### Task 16: Cleanup and device check

**Files:** Delete `Services/MusicBrainzRateLimiter.cs`, `Services/MusicBrainzResponses.cs`; Modify `ArtistProfileService.cs`, `IArtistProfileService.cs`, `ServiceCollectionExtensions.cs`, `ProviderNames.cs`, stale comments (`SharedVideoDtos.cs`, `ISharedVideoService.cs`, `KaraokeTitleRules.cs`, `RemoteSearchStatus.cs`, `ISongRepository.cs`, `ArtistSuggestionDto.cs`)

- Remove `GetAsync`, `AdoptPhotoIfMissingAsync`, MusicBrainz reading code, the limiter registration, `ProviderNames.MusicBrainz` (the migration keeps its literal).

- [ ] Add failing test `ArtistProfile_Lookup_RequestsOnlyWikimediaHosts` (`[AC] REQ-WIKI-01`) if not already covered; delete the code
- [ ] Grep production code for `musicbrainz` and `coverartarchive`: only migrations and the `"MB"` badge case may remain
- [ ] Build, full test run, commit `refactor: remove MusicBrainz`
- [ ] Emulator check: artist suggestions, preview and credit on both pages, licence link opens, lists show artist photo or placeholder, video rows keep thumbnails, upgrade over an existing database
- [ ] Record the AC traceability matrix in `task-log.md`; update the folder README status
