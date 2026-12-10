# Task Log — drop MusicBrainz and use one consistent song image source

## Implementation run (autonomous, authorized 2026-12-10)

Authorization: plan, implement in worktrees, test and merge to develop. Not covered: push, phone deploy, deleting worktrees or phone data, the locked-title/lyrics item.

### Checkpoint (live — overwrite on each ping)
**Pinged:** 2026-12-10
**Branch / worktree:** develop (docs) / one agent worktree per running task
**Step:** wave 3 of 12 — last completed: task 2 merged — now attempting: task 3
**Build/test state:** develop 2338/2338
**Next command:** when task 3 reports, merge, test, then task 6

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
