---
id: remove-production-code-nobody-calls
title: Remove production code nobody calls
status: 💡 Pending
target: 2027-01-01
section: DevCycleCraft
parent: test-suite-reduction
goal: Delete service and repository methods that only tests use, so they stop attracting tests.
gate: Starts after the reduction is merged.
kind: change
---

# Remove production code nobody calls

Delete service and repository methods that only tests use, so they stop attracting tests.


## Candidates found by the audit

Search for callers again before removing each one.

- `SongService.CreateSongAsync`: integration tests use it for setup, so they need another way to seed songs.
- `VenueService.CreateVenueAsync`, `VenueService.UpdateVenueAsync`
- `CatalogRepository.CountByArtistAsync` (not the `SongRepository` method of the same name, which is used)
- `SongRepository.GetByTitlesCollatedAsync`, `PersonRepository.SearchByNameOrEmailAsync`
- `PersonService.GetPersonByNameAsync`, `SongKaraokeUrlService.GetSuggestedUrlAsync`
- `SongLyricsService.FindLyricsAsync`, `ArtistService.GetDeleteConfirmationAsync`
- `NullWhatsNewService`

`NextSingerAlertService` is not a candidate: the queue spec keeps it for a later release.
