# Tasks — Drop MusicBrainz, one song image source

Plan: `plan.md` (files, signatures, tests, planning decisions). Markers: `[ ]` available, `[~]` claimed, `[x]` committed.

Removal tasks (4, 5, 6) run first, consumers before types, so every commit builds. Additions then follow Domain, Infra, Services, UI.

Waves (max 4): W1 = 1, 4, 5 · W2 = 2 · W3 = 3 · W4 = 6 · W5 = 7 · W6 = 8, 9 · W7 = 10 · W8 = 11, 12a, 13 · W9 = 12b · W10 = 14, then 15 · W11 = 16a · W12 = 16b.

## Phase 1 — Domain and removals

- [x] **1. Music act rule** [P]
  - Depends: none
  - Produces: `MusicActRules`, `WikidataArtist`, `IWikidataArtistSearch`, `ProviderNames.Wikidata`
  - Consumes: —
  - Risk: Medium — decides which artist gets a photo
  - Files owned: `Domain/Rules/MusicActRules.cs`, `Contracts/DTOs/WikidataArtist.cs`, `Domain/ServicesInterfaces/IWikidataArtistSearch.cs`, `Domain/Constants/ProviderNames.cs`
  - Demo: `MusicActRulesTests` pass
  - Review lane: Standard

- [x] **4. Remove the releases list** [P]
  - Depends: none
  - Produces: 4-field `ArtistProfileDto`
  - Consumes: —
  - Risk: Low — removal only
  - Files owned: `ArtistFormPage.xaml`, `ArtistFormViewModel.cs`, `ArtistProfileDto.cs`, `ArtistProfileService.cs`
  - Demo: artist page shows no releases; description stays
  - Review lane: Standard

- [x] **5. Remove post-pick ID lookup and iTunes art** [P]
  - Depends: none
  - Produces: remote title rows without images
  - Consumes: —
  - Risk: Medium — changes the song form pick flow
  - Files owned: `ISongSuggestionService.cs`, `SongSuggestionService.cs`, `SongFormViewModel.cs`
  - Demo: online title rows show the placeholder and "Apple Music"
  - Review lane: Standard

- [x] **6. Remove release and artist IDs from the save flow** [SEQUENTIAL]
  - Depends: 3, 5 (the MusicBrainz provider must be gone, it sets `ReleaseMbid`)
  - Produces: `SongImageResolver.Resolve(songImage, artistImage)`
  - Consumes: —
  - Risk: Medium — ten files, one compile unit
  - Files owned: see plan Task 6
  - Demo: list, song page and local rows show upload, else artist, else placeholder
  - Review lane: Elevated

## Phase 2 — Infra [SEQUENTIAL]

- [x] **7. Migration: photo credit columns, clear MusicBrainz data and web song pictures** [SEQUENTIAL]
  - Depends: 6
  - Produces: `Artist.PhotoCredit`, `PhotoLicenseUrl`, `PhotoDeclined`
  - Consumes: —
  - Risk: High — edits user data and FTS-backed table
  - Files owned: entities, EF configs, `Infra/Migrations/*`
  - Demo: migration tests pass on real SQLite
  - Review lane: Architectural

## Phase 3 — Services

- [x] **2. Wikidata artist search** [SEQUENTIAL]
  - Depends: 1
  - Produces: `WikidataArtistSearch`, `UserAgentBuilder`
  - Consumes: Task 1
  - Risk: Medium — new external API; alias response unverified
  - Files owned: new service files, `ServiceCollectionExtensions.cs`, `MusicBrainzProvider.cs`
  - Demo: service tests pass
  - Review lane: Standard

- [x] **3. Wikidata artist suggestions; delete MusicBrainz provider** [SEQUENTIAL]
  - Depends: 2, 5
  - Produces: `ArtistSuggestionDto.Description`
  - Consumes: `IWikidataArtistSearch`
  - Risk: Medium
  - Files owned: `ArtistSuggestionService.cs`, `ArtistSuggestionDto.cs`, `ServiceCollectionExtensions.cs`, `MusicBrainzProvider.cs`
  - Demo: artist add mode lists Wikidata acts
  - Review lane: Standard

- [x] **8. Picture changes clear the credit** [P]
  - Depends: 7
  - Produces: decline rule
  - Consumes: new columns
  - Risk: Medium — state mutation
  - Files owned: `ArtistService.cs`
  - Demo: removing an automatic photo marks it declined
  - Review lane: Standard

- [x] **9. Artist profile, lookup and preview (includes BUG-102)** [P]
  - Depends: 1, 2, 4, 7
  - Produces: BUG-102 fix, `GetProfileAsync`, `GetProfileForArtistAsync`, `LookupAndAdoptAsync`, `PreviewAsync`, `ArtistPictureDto`
  - Consumes: search, rule, columns
  - Risk: High — writes artist data from external matches
  - Files owned: `ArtistProfileService.cs`, `IArtistProfileService.cs`, `ArtistProfileDto.cs`, `ArtistPictureDto.cs`, `ServiceCollectionExtensions.cs`, `Bug102RegressionTests.cs`
  - Demo: BUG-102 test seen to fail, then pass; service tests pass
  - Review lane: Elevated

- [x] **10. Background lookup queue** [SEQUENTIAL]
  - Depends: 9
  - Produces: `IArtistPhotoLookupQueue`
  - Consumes: `LookupAndAdoptAsync`
  - Risk: High — concurrency and DI scopes
  - Files owned: interface, queue, `ServiceCollectionExtensions.cs`, `FakeArtistPhotoLookupQueue.cs`, `UnitOfWorkTestHost.cs`
  - Demo: queue tests pass
  - Review lane: Elevated

- [x] **11. Song Save enqueues the lookup** [P]
  - Depends: 6, 10
  - Produces: lookup after Save
  - Consumes: `IArtistPhotoLookupQueue`
  - Risk: Medium
  - Files owned: `SongService.cs`
  - Demo: Save returns at once; photo appears on next load
  - Review lane: Standard

## Phase 4 — UI

- [x] **12a. Artist form ViewModel: lookup and Save** [P]
  - Depends: 3, 4, 9, 10
  - Produces: lookup on open and after Save
  - Consumes: lookup, queue, suggestions
  - Risk: Medium
  - Files owned: `ArtistFormViewModel.cs`
  - Demo: ViewModel tests pass
  - Review lane: Standard

- [~] **12b. Artist form ViewModel: preview and credit** [SEQUENTIAL]
  - Depends: 12a
  - Produces: display and credit properties
  - Consumes: `PreviewAsync`
  - Risk: Medium — late async answers
  - Files owned: `ArtistFormViewModel.cs`
  - Demo: ViewModel tests pass
  - Review lane: Standard

- [x] **13. Song form ViewModel** [P]
  - Depends: 6, 9
  - Produces: preview and credit properties
  - Consumes: `PreviewAsync`
  - Risk: Medium — late async answers
  - Files owned: `SongFormViewModel.cs`
  - Demo: ViewModel tests pass
  - Review lane: Standard

- [ ] **14. Artist page credit** [SEQUENTIAL]
  - Depends: 12b
  - Produces: credit under the picture
  - Consumes: Task 12b properties
  - Risk: Low
  - Files owned: `ArtistFormPage.xaml(.cs)`, `ArtistFormViewModel.cs`
  - Demo: credit and licence link under a Commons photo
  - Review lane: Standard

- [ ] **15. Song page credit** [SEQUENTIAL]
  - Depends: 13, 14
  - Produces: credit under the picture
  - Consumes: Task 13 properties
  - Risk: Low
  - Files owned: `SongFormPage.xaml(.cs)`
  - Demo: same on the song page
  - Review lane: Standard

- [ ] **16a. Remove remaining MusicBrainz code** [SEQUENTIAL]
  - Depends: 11, 14, 15
  - Produces: no MusicBrainz code
  - Consumes: all
  - Risk: Medium — final integration
  - Files owned: see plan Task 16a
  - Demo: full test run passes; grep clean
  - Review lane: Elevated

- [ ] **16b. Device check and traceability** [SEQUENTIAL]
  - Depends: 16a
  - Produces: AC traceability matrix
  - Consumes: all
  - Risk: Low — verification only
  - Files owned: `task-log.md`, `README.md`
  - Demo: emulator walkthrough passes
  - Review lane: Standard
