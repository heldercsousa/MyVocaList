# Tasks — Drop MusicBrainz, one song image source

Plan: `plan.md` (files, signatures, tests, spec gaps G1 to G7). Markers: `[ ]` available, `[~]` claimed, `[x]` committed.

Removal tasks (4, 5, 6) run first, consumers before types, so every commit builds. Additions then follow Domain, Infra, Services, UI.

Waves (max 4): W1 = 1, 4, 5 · W2 = 2 · W3 = 3 · W4 = 6 · W5 = 7 · W6 = 8, 9 · W7 = 10 · W8 = 11, 12, 13 · W9 = 14, then 15 · W10 = 16.

## Phase 1 — Domain and removals

- [ ] **1. Music act rule** [P]
  - Depends: none
  - Produces: `MusicActRules`, `WikidataArtist`, `IWikidataArtistSearch`, `ProviderNames.Wikidata`
  - Consumes: —
  - Risk: Medium — decides which artist gets a photo
  - Files owned: `Domain/Rules/MusicActRules.cs`, `Contracts/DTOs/WikidataArtist.cs`, `Domain/ServicesInterfaces/IWikidataArtistSearch.cs`, `Domain/Constants/ProviderNames.cs`
  - Demo: `MusicActRulesTests` pass
  - Review lane: Standard

- [ ] **4. Remove the releases list** [P]
  - Depends: none
  - Produces: 4-field `ArtistProfileDto`
  - Consumes: —
  - Risk: Low — removal only
  - Files owned: `ArtistFormPage.xaml`, `ArtistFormViewModel.cs`, `ArtistProfileDto.cs`, `ArtistProfileService.cs`
  - Demo: artist page shows no releases; description stays
  - Review lane: Standard

- [ ] **5. Remove post-pick ID lookup and iTunes art** [P]
  - Depends: none
  - Produces: remote title rows without images
  - Consumes: —
  - Risk: Medium — changes the song form pick flow
  - Files owned: `ISongSuggestionService.cs`, `SongSuggestionService.cs`, `SongFormViewModel.cs`
  - Demo: online title rows show the placeholder and "Apple Music"
  - Review lane: Standard

- [ ] **6. Remove release and artist IDs from the save flow** [SEQUENTIAL]
  - Depends: 3, 5 (the MusicBrainz provider must be gone, it sets `ReleaseMbid`)
  - Produces: `SongImageResolver.Resolve(songImage, artistImage)`
  - Consumes: —
  - Risk: Medium — ten files, one compile unit
  - Files owned: see plan Task 6
  - Demo: list, song page and local rows show upload, else artist, else placeholder
  - Review lane: Elevated

## Phase 2 — Infra [SEQUENTIAL]

- [ ] **7. Migration: photo credit columns, clear MusicBrainz data** [SEQUENTIAL]
  - Depends: 6
  - Produces: `Artist.PhotoCredit`, `PhotoLicenseUrl`, `PhotoDeclined`
  - Consumes: —
  - Risk: High — edits user data and FTS-backed table
  - Files owned: entities, EF configs, `Infra/Migrations/*`
  - Demo: migration tests pass on real SQLite
  - Review lane: Architectural

## Phase 3 — Services

- [ ] **2. Wikidata artist search** [SEQUENTIAL]
  - Depends: 1
  - Produces: `WikidataArtistSearch`, `UserAgentBuilder`
  - Consumes: Task 1
  - Risk: Medium — new external API; alias response unverified
  - Files owned: new service files, `ServiceCollectionExtensions.cs`, `MusicBrainzProvider.cs`
  - Demo: service tests pass
  - Review lane: Standard

- [ ] **3. Wikidata artist suggestions; delete MusicBrainz provider** [SEQUENTIAL]
  - Depends: 2, 5
  - Produces: `ArtistSuggestionDto.Description`
  - Consumes: `IWikidataArtistSearch`
  - Risk: Medium
  - Files owned: `ArtistSuggestionService.cs`, `ArtistSuggestionDto.cs`, `ServiceCollectionExtensions.cs`, `MusicBrainzProvider.cs`
  - Demo: artist add mode lists Wikidata acts
  - Review lane: Standard

- [ ] **8. Picture changes clear the credit** [P]
  - Depends: 7 (waits on G1, G7)
  - Produces: decline rule
  - Consumes: new columns
  - Risk: Medium — state mutation
  - Files owned: `ArtistService.cs`
  - Demo: removing an automatic photo marks it declined
  - Review lane: Standard

- [ ] **9. Artist profile, lookup and preview** [P]
  - Depends: 1, 2, 4, 7 (G4)
  - Produces: `GetProfileAsync`, `LookupAndAdoptAsync`, `PreviewAsync`, `ArtistPictureDto`
  - Consumes: search, rule, columns
  - Risk: High — writes artist data from external matches
  - Files owned: `ArtistProfileService.cs`, `IArtistProfileService.cs`, `ArtistProfileDto.cs`, `ArtistPictureDto.cs`, `ServiceCollectionExtensions.cs`
  - Demo: service tests pass
  - Review lane: Elevated

- [ ] **10. Background lookup queue** [SEQUENTIAL]
  - Depends: 9
  - Produces: `IArtistPhotoLookupQueue`
  - Consumes: `LookupAndAdoptAsync`
  - Risk: High — concurrency and DI scopes
  - Files owned: interface, queue, `ServiceCollectionExtensions.cs`
  - Demo: queue tests pass
  - Review lane: Elevated

- [ ] **11. Song Save enqueues the lookup** [P]
  - Depends: 6, 10
  - Produces: lookup after Save
  - Consumes: `IArtistPhotoLookupQueue`
  - Risk: Medium
  - Files owned: `SongService.cs`
  - Demo: Save returns at once; photo appears on next load
  - Review lane: Standard

## Phase 4 — UI

- [ ] **12. Artist form ViewModel** [P]
  - Depends: 3, 4, 9, 10 (G2, G3, G4)
  - Produces: display and credit properties
  - Consumes: preview, queue, suggestions
  - Risk: Medium
  - Files owned: `ArtistFormViewModel.cs`
  - Demo: ViewModel tests pass
  - Review lane: Standard

- [ ] **13. Song form ViewModel** [P]
  - Depends: 6, 9 (G5)
  - Produces: preview and credit properties
  - Consumes: `PreviewAsync`
  - Risk: Medium — late async answers
  - Files owned: `SongFormViewModel.cs`
  - Demo: ViewModel tests pass
  - Review lane: Standard

- [ ] **14. Artist page credit** [SEQUENTIAL]
  - Depends: 12
  - Produces: credit under the picture
  - Consumes: Task 12 properties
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

- [ ] **16. Remove remaining MusicBrainz code; device check** [SEQUENTIAL]
  - Depends: 11, 14, 15
  - Produces: no MusicBrainz code
  - Consumes: all
  - Risk: Medium — final integration
  - Files owned: see plan Task 16
  - Demo: emulator walkthrough passes
  - Review lane: Elevated
