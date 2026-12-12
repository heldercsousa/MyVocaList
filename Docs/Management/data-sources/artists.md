# Artist search, artist photo and song image

**Sources:** Wikidata (name search and description), Wikimedia Commons (photo).

| Need | Rule |
|------|------|
| Artist suggestions | Local artists first, then Wikidata music acts, labelled "Wikidata" with their description |
| Description | English only |
| Artist photo | The Commons picture of the Wikidata entry, with author, licence and licence link shown on the song and artist pages, not in lists. No licence information means no photo |
| Song image | Uploaded picture, else the artist's picture, else the note placeholder. An uploaded picture is never replaced |

**Spec:** [`REQ-WIKI-*`](../BusinessFeatures/music-sourcing-strategy/changes/2026-12-10-drop-musicbrainz-and-use-one-consistent-song-image-source/requirements.md)

**Code:** `Services/WikidataArtistSearch.cs`, `Services/ArtistSuggestionService.cs`, `Contracts/DTOs/WikidataArtist.cs`

## Terms and risks

- Commons images carry individual licences; many require attribution. Lists show the photo without a credit: to check in the legal review.
- There is no discography source since MusicBrainz was dropped.
