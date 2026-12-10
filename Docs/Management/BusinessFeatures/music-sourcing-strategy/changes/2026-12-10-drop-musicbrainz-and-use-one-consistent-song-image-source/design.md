# Design — Drop MusicBrainz, one song image source

Why: one image per song that is the same while picking, after saving and in lists, from a free source whose licence allows it.

## Approaches

| Online artist suggestions | Trade-off |
|---|---|
| **Wikidata name search (picked)** | Suggestions stay and the pick leads to the photo; description filtering can miss or let one through |
| Library only | Simplest; photo must be matched by name, more wrong matches |
| iTunes artist search | Second source, no link to the photo, terms tied to store promotion |

Images in online title rows: iTunes art rejected (legal doubt); Commons lookups per row rejected (requests per keystroke, same face on every song of an artist).

Music-act filter: description words (picked: no extra request; the written rule matched 37 of 37 famous names, see `findings.md`). Rejected: filtering on instance-of / occupation claims (one more request per result).

## Parts

| Part | Change |
|---|---|
| New Wikidata artist search | `wbsearchentities` (`en`, then `pt` when no music act), `uselang=en`; implements the remote side of `ArtistSuggestionService`. Provider name `Wikidata`. Same User-Agent builder as today |
| `ArtistProfileService` | Takes a Wikidata ID (or a name, resolved by the automatic match); keeps `wbgetentities` and Commons `imageinfo`; drops the MusicBrainz call and discography. Returns the ID it used |
| Adoption | Same local-copy import as today; also stores ID, credit and licence link on the artist. Runs after Save returns (today `SongService` awaits it) |
| `SongSuggestionService` | Post-pick ID lookup removed (replaces REQ-ITS-11); artwork not carried to rows or form (replaces REQ-ITS-10) |
| `SongImageResolver` | Song picture → artist picture → none; Cover Art Archive branch removed |
| Song and artist pages | Credit line under the picture; releases list removed |
| Removed | `MusicBrainzProvider`, `MusicBrainzRateLimiter`, their DI registrations, `ReleaseGroupDto`, `Song.ReleaseMbid` |

## Data (one EF migration)

- `Artist`: add `PhotoCredit`, `PhotoLicenseUrl` (nullable), `PhotoDeclined` (bool, default false).
- `Song`: drop `ReleaseMbid`.
- Clear `ExternalProvider`/`ExternalId` where the provider is `MusicBrainz`, on songs and artists (as `ClearDeezerProvenance` did).
- Photos adopted before this change keep no stored credit and cannot be told apart from uploads. Left as they are: the app is not in production.

## Constraints

- Name equality for the automatic match compares one remote label with one name (ordinal, ignore case). It is not a database search or deduplication; those stay on collation.
- `ExternalId` has a unique index on artists, hence REQ-WIKI-09.
- No HTTP inside a unit-of-work scope.
- `AutocompleteField` is governed: this design needs no change to it. If one turns out to be needed, stop and raise a separate task.

## Replaces

REQ-MSRC-02, 03, 08, 09 (releases), 13, 16, 17, 18; REQ-ITS-10, 11; REQ-SFT-49; the identity sentence of REQ-PIC-37 and the add-mode picture of REQ-PIC-35/37 (REQ-WIKI-13). REQ-MSRC-10 stays for the artist page. REQ-MSRC-15 stays, extended by REQ-WIKI-08 and 10.

## Rules left without any song to apply to

Apple Music picks store no external identity (their terms), so since the move to iTunes new picks are already treated as local songs. Clearing the MusicBrainz identities makes that true of every song. As a result these rules stay in the code but apply to no song: frozen Title and Artist (REQ-SLD-12 to 15, 30, 36 to 38), lyrics lookup on first open (REQ-SLD-19) and the external-identity duplicate guard (REQ-SFT-26, 39). The duplicate check on artist, title and version (REQ-SFT-22) still applies.

This change does not alter those rules. Whether songs picked from Apple Music should be frozen and get lyrics on first open is Helder's decision, proposed as a separate item.

## Risks

- A wrong automatic match shows the wrong person's face; the user can remove it or upload another.
- Whether credit on the pages only (not lists) satisfies CC BY / CC BY-SA, and personality rights in a paid app, are not verified: legal review.
- Test coverage was measured on famous names only (`findings.md`); a real catalog will have more gaps.

## Left to the builder

Class and file names, task split, layout of the credit line (MD3 supporting text).
