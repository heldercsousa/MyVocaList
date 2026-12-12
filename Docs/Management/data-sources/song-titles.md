# Song title suggestions

**Source:** iTunes Search API. Local songs are listed first.

| | |
|---|---|
| Access | No key. The app stays within 20 calls a minute |
| Shown in the app | Label "Apple Music". No iTunes artwork (the note placeholder) |
| Stored | Title and artist name of a pick. No external identity |
| Spec | [iTunes change](../BusinessFeatures/music-sourcing-strategy/changes/2026-11-28-song-title-suggestions-come-from-the-itunes-search-api-ranked-by-popularity/README.md) (`REQ-ITS-*`), amended by [`REQ-WIKI-12`](../BusinessFeatures/music-sourcing-strategy/changes/2026-12-10-drop-musicbrainz-and-use-one-consistent-song-image-source/requirements.md): the parts of `REQ-ITS-10`, `11` and `12` about artwork and MusicBrainz no longer apply |
| Code | `Services/ITunesSearchProvider.cs`, `Services/ITunesRequestBudget.cs`, `Services/SongSuggestionService.cs` |

## Terms and risks

- Apple's page says the Search API content is meant to promote Apple store content, so use here is a grey area. To check in the legal review.
- It stays because it is already built (Helder, 2026-11-28). It cannot be relied on at launch.

## Alternatives

- [Song search alternatives (2026-11-28)](../BusinessFeatures/music-sourcing-strategy/findings-song-search-alternatives-2026-11-28.md)
- YouTube as a source of song metadata: [videos.md](videos.md#youtube-as-a-song-metadata-source)
