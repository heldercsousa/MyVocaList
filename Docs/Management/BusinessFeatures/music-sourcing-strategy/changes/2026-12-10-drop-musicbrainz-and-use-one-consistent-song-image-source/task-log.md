# Task Log — drop MusicBrainz and use one consistent song image source

## Implementation run (autonomous, authorized 2026-12-10)

Authorization: plan, implement in worktrees, test and merge to develop. Not covered: push, phone deploy, deleting worktrees or phone data, the locked-title/lyrics item.

### Checkpoint (live — overwrite on each ping)
**Pinged:** 2026-12-10
**Branch / worktree:** develop (docs) / one agent worktree per running task
**Step:** wave 8 of 12 — last completed: task 10 merged — now attempting: tasks 11, 12a, 13 in parallel
**Build/test state:** develop 2362/2362
**Next command:** when 11, 12a, 13 report, merge, test, then task 12b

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
