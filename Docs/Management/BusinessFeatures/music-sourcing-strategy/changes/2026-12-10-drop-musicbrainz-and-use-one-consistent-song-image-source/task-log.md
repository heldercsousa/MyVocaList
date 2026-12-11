# Task Log — drop MusicBrainz and use one consistent song image source

## Implementation run (autonomous, authorized 2026-12-10)

Authorization: plan, implement in worktrees, test and merge to develop. Not covered: push, phone deploy, deleting worktrees or phone data, the locked-title/lyrics item.

### Checkpoint (live — overwrite on each ping)
**Pinged:** 2026-12-10
**Branch / worktree:** develop (docs) / one agent worktree per running task
**Step:** all tasks done; waiting for the phone test
**Build/test state:** develop 2394/2394, Android build 0 errors
**Next command:** Google Drive debug deploy, then phone test

**Context manifest (read ONLY these to resume — no Glob):**
- `Docs/Management/BusinessFeatures/music-sourcing-strategy/changes/2026-12-10-drop-musicbrainz-and-use-one-consistent-song-image-source/tasks.md` — waves and state
- same folder `plan.md` — per-task instructions
- same folder `requirements.md` and `design.md` — contract

## Wave 1 — tasks 1, 4, 5 — Status: To Review

Merged into develop (fc185562, ac207183, d2d22dcc).

### Changed files
- Task 1: `Domain/Rules/MusicActRules.cs`, `Contracts/DTOs/WikidataArtist.cs`, `Domain/ServicesInterfaces/IWikidataArtistSearch.cs`, `Domain/Constants/ProviderNames.cs`, `Tests/Unit/Domain/MusicActRulesTests.cs`
- Task 4: `Contracts/DTOs/ArtistProfileDto.cs`, `Domain/ServicesInterfaces/IArtistProfileService.cs`, `Services/ArtistProfileService.cs`, `MyVocaList/UI/Pages/Artists/ArtistFormPage.xaml`, `MyVocaList/UI/ViewModels/ArtistFormViewModel.cs`, three test files
- Task 5: `Services/ISongSuggestionService.cs`, `Services/SongSuggestionService.cs`, `MyVocaList/UI/ViewModels/SongFormViewModel.cs`, three test files

### Verification
- Merged develop: first test run 2330/2331; the failure was `SongFormViewModelFrozenArtistTests.EditMode_LocalOnlySongAfterLoad_ArtistBecomesEditableAndNotifies` (known flaky, "Collection was modified" inside the test). Rerun 2331/2331. Android build 0 errors.
- Not yet checked on a device (task 16b).

## Wave 2 — task 2 — Status: To Review

Merged into develop (b9b49798). Merged develop tests 2338/2338.

### Changed files
- `Services/WikidataArtistSearch.cs`, `Services/UserAgentBuilder.cs`, `Services/MusicBrainzProvider.cs`, `MyVocaList/Extensions/ServiceCollectionExtensions.cs`, three test files

## Wave 3 — task 3 — Status: To Review

Merged into develop (5de1fb29). Implementor saw `PersonRepositoryTests.GetPagedAsync_WithQuery_FiltersResults` fail once and pass on rerun (possibly flaky, not investigated).

### Changed files
- `ArtistSuggestionService`, `ArtistSuggestionDto`, `ServiceCollectionExtensions`, related tests; `MusicBrainzProvider` and its tests deleted

## Wave 4 — task 6 — Status: To Review

Merged into develop (a69ce9e1). Implementor saw `PersonRepositoryTests.GetSameNameAsync_NameOnlyIncludeIdentityMatch_ReturnsExactNameOnlyMatch` fail once and pass on rerun (possibly flaky, not investigated).

### Changed files
- 10 production and 13 test files (`git show --stat a69ce9e1`); also removed `MusicSearchResultDto.ExternalArtistId`

## Wave 5 — task 7 (migration) — Status: To Review

Merged into develop (c43699f3). Orchestrator read the migration: native DROP COLUMN, no table rebuild, clears MusicBrainz identities and `http%` song pictures only. Develop tests 2320/2320. `dotnet-ef` tool 9.0.6 is older than runtime 10.0.0 (warning only).

### Changed files
- `Domain/Entity/{Artist,Song}.cs`, `Infra/EntityEFConfig/{Artist,Song}Configuration.cs`, migration `20261210221333_ArtistPhotoCreditAndDropMusicBrainz` + snapshot, `Tests/Integration/Migrations/ArtistPhotoCreditAndDropMusicBrainzTests.cs`, one ViewModel test

## Wave 6 — tasks 8 and 9 — Status: To Review

Merged into develop (8986b527, f8ae8b5c, daeabb78). First merged run 2355/2356 (the known flaky ViewModel test), rerun 2356/2356.

### Changed files
- Task 8: `Services/ArtistService.cs`, `Tests/Unit/Services/ArtistServiceTests.cs`
- Task 9: `Services/ArtistProfileService.cs`, `Domain/ServicesInterfaces/IArtistProfileService.cs`, `Contracts/DTOs/{ArtistProfileDto,ArtistPictureDto}.cs`, `MyVocaList/Extensions/ServiceCollectionExtensions.cs`, tests incl. `Tests/Integration/UnitOfWork/Bug102RegressionTests.cs`

### BUG-102
Red: `System.InvalidOperationException : Boolean carries no success signal. Implement IUnitOfWorkOutcome, or use the no-signal ExecuteAsync overload`. Green after f8ae8b5c.

### Calls made during implementation
- Saving the same picture reference still updates `UpdatedAt`; "change nothing" applies to the credit fields.
- `GetProfileForArtistAsync` returns an empty profile for an artist that no longer exists.

## Wave 7 — task 10 — Status: To Review

Merged into develop (3b151df0 plus merge commit). Merged run 2362/2362. The implementor saw one failure on its branch in `SongServiceSaveFromFormPictureRealStackTests.SaveFromFormAsync_EditChangesToExistingArtistWithoutPicture_PersistsTheFill`, which passed on rerun; cause not investigated.

### Changed files
- `Domain/ServicesInterfaces/IArtistPhotoLookupQueue.cs`, `Services/ArtistPhotoLookupQueue.cs`, `MyVocaList/Extensions/ServiceCollectionExtensions.cs`
- `Tests/Unit/Services/ArtistPhotoLookupQueueTests.cs`, `Tests/Infrastructure/{FakeArtistPhotoLookupQueue,UnitOfWorkTestHost}.cs`

## Wave 8 — tasks 11, 12a, 13 — Status: To Review

Merged into develop (a6cf571d, ffe91b30, 624e7708 plus merge commits). Merged run 2383/2383.

### Changed files
- Task 11: `Services/SongService.cs`, `Tests/Unit/Services/{SongServiceSaveFromFormArtistProfileTests,SongServiceSaveFromFormTests}.cs`
- Task 12a: `MyVocaList/UI/ViewModels/ArtistFormViewModel.cs`, `Tests/Unit/ViewModels/{ArtistFormViewModelTests,ArtistFormViewModelImageTests}.cs`
- Task 13: `SongFormViewModel.cs` (new `IArtistProfileService` dependency), `SongFormViewModelPictureTests.cs`, 15 test files (constructor argument)

### Calls made during implementation
- Editing an artist skips the automatic lookup while an upload or removal is pending.
- Adding an artist queues no lookup if storing the picked picture fails.
- Task 13: no failing (Red) run was observed before the tests passed.

## Wave 9 — task 12b — Status: To Review

Merged into develop (1e5308a5 plus merge commit). Merged run 2386/2386. Preview and credit are not visible until task 14.

### Changed files
- `MyVocaList/UI/ViewModels/ArtistFormViewModel.cs`, `Tests/Unit/ViewModels/ArtistFormViewModelImageTests.cs`

### Tests removed
Five add-mode Deezer-picture tests (REQ-PIC-35, 36, 37). design.md replaces that add-mode picture with the Commons preview (REQ-WIKI-13); REQ-PIC-36 add mode follows from it.

## Task 14 — artist page credit — Status: To Review

Merged into develop (1642ce2b plus merge commit). Android build 0 errors on the branch; emulator check is part of 16b.

### Changed files
- `MyVocaList/UI/Pages/Artists/ArtistFormPage.xaml(.cs)`, `MyVocaList/UI/ViewModels/ArtistFormViewModel.cs`

## Task 15 — song page credit — Status: To Review

Merged into develop (2bec8a08 plus merge commit). Android build 0 errors, 2386/2386 on the branch; emulator check is part of 16b.

### Changed files
- `MyVocaList/UI/Pages/Songs/SongFormPage.xaml(.cs)`

## Intermittent tests — Status: To Review

555b6faf merged; develop 2386/2386; five branch runs green. Tests only. The four failures did not reproduce in 8 baseline runs, so the causes are inferred: one shared list written by two threads; teardowns clearing every SQLite pool, including parallel tests' connections.

### Changed files
- `Tests/` (32 files, incl. new `Tests/Infrastructure/SqliteTestDatabase.cs`)

## Task 16a — remaining MusicBrainz code removed — Status: To Review

00d9b729 merged; develop 2379/2379 (obsolete tests deleted), Android build 0 errors on the branch. The "MusicBrainz" => "MB" provider badge stays (plan allows). The new Wikimedia-hosts test was never seen failing.

### Changed files
- 23 files; deleted `Services/MusicBrainzRateLimiter.cs`, `Services/MusicBrainzResponses.cs`

## Task 16b — emulator check — Status: To Review
Emulator, develop f9ddaa34, upgraded in place over the existing database.

Passed: app opens after the upgrade, own upload kept, artist suggestions with description, artist photo and credit, licence link opens the browser (it stopped at the browser first-run screen), song picture and credit, photo still there after reopening (BUG-102), lists show images, video rows keep thumbnails, artist suggestions in the song form (BUG-092 not reproduced).

Not verified: removal of web-address song pictures (the database had none); list image recycling (only 3 songs and 5 artists).

Findings (being fixed): app froze and stopped responding after picking a suggested artist on New Artist; credit and description unreadable in dark theme; description in Portuguese on an English device; first launch hit one startup "not responding". Seen, cause not checked: with the keyboard open on New Song the header slides under the status bar.

### Changed files
None (verification only).

## Emulator findings — fixes — Status: To Review
- Unreadable credit and description (e20c03c3): the labels had no text colour. UI only; manual check on the emulator.
- Portuguese description (a5e3cc5e): `ArtistProfileService` preferred the `pt` description. Now `en` only (REQ-WIKI-02); test seen failing first. Three older assertions that encoded the Portuguese preference were updated with the requirement.
- Freeze after picking a suggested artist: cause not proven, nothing changed. The log has no main-thread stack; emulator was under heavy disk and memory load. Ruled out by reading the code: pick loop, database or image work on the UI thread.
- 2,392 tests passed; Android build 0 errors.

### Changed files
- MyVocaList/UI/Pages/Artists/ArtistFormPage.xaml
- MyVocaList/UI/Pages/Songs/SongFormPage.xaml
- Services/ArtistProfileService.cs
- Tests/Unit/Services/ArtistProfileServiceTests.cs

## Emulator re-check and second text fix — Status: To Review
Re-check passed: credit and description readable and in English (dark theme; light theme not verified, the app stays dark), picking a suggested artist twice did not freeze. It found more unreadable text on the song form (fe974676, UI only).

### Changed files
- MyVocaList/UI/Pages/Songs/SongFormPage.xaml
- MyVocaList/UI/Pages/Artists/ArtistFormPage.xaml

## AC traceability (REQ-WIKI)

| AC | Implementation | Test |
|---|---|---|
| 01 no MusicBrainz request | Tasks 3–6, 16a | WikidataRegistrationTests.AddAppServices_RegistersNoMusicBrainzProvider |
| 02 no releases list | Task 4 | ArtistProfileServiceTests.ArtistProfile_Lookup_RequestsOnlyWikimediaHosts; list absence by code removal |
| 03 data edited in place | migration (7) | ArtistPhotoCreditAndDropMusicBrainzTests.Up_ClearsMusicBrainzIdentity_KeepsRowsNamesLinks |
| 04 Wikidata suggestions | Wikidata client/provider (1–3) | WikidataRegistrationTests; suggestion-service tests |
| 05 picked ID stored | ArtistService, ArtistFormViewModel | ArtistServiceTests.UpdateArtist_Rename_KeepsWikidataIdAndDecline |
| 06 Commons photo, licence required | ArtistProfileService | ArtistProfileServiceTests.GetProfile_NoLicence_NoPhoto |
| 07 when looked up | ArtistPhotoLookupQueue, SongService | SongServiceSaveFromFormArtistProfileTests.SaveFromForm_NewArtist_Enqueues |
| 08 credit stored, upload kept | ArtistService, ArtistProfileService | ArtistServiceTests.SetArtistImage_Upload_ClearsCredit |
| 09 automatic match | MusicActRules | MusicActRulesTests.AutomaticMatch_* |
| 10 removed photo not refetched | ArtistService | ArtistServiceTests.SetArtistImage_RemoveAutomaticPhoto_ClearsCreditAndDeclines |
| 11 song picture order | SongImageResolver, projections | SongListItemProjectionTests.*_UsesArtistPicture |
| 12 no iTunes art | SongSuggestionService | SongSuggestionITunesTests; SongFormViewModelImageTests |
| 13 preview | form ViewModels | ArtistFormViewModelImageTests.Preview_* |
| 14 credit shown | form pages and ViewModels | ArtistFormViewModelImageTests.Credit_* |
| 15 video thumbnails kept | unchanged | SongServiceSaveFromFormVideoInfoTests (not tagged REQ-WIKI-15) |
| 16 web song pictures cleared | migration | ArtistPhotoCreditAndDropMusicBrainzTests.Up_ClearsWebSongPictures_KeepsUploadsAndArtistPictures |
