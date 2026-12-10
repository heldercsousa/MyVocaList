# Requirements — Drop MusicBrainz, one song image source

Decisions (Helder, 2026-12-10): abandon MusicBrainz; free sources only; Wikimedia Commons artist photo or a placeholder; Wikidata name search for online artist suggestions; own uploads stay first; no iTunes art; YouTube thumbnails stay on video rows; credit on the song and artist pages, not in lists. Items marked *(my call)* were not discussed: correct them at review.

"Music act" = a Wikidata search result whose English description contains one of: band, singer, musician, group, duo, trio, quartet, rapper, songwriter, composer, orchestra, ensemble, and none of: album, discography, song, single (whole words). "Automatic match" = the first music act, in Wikidata's order, whose label or matched alias equals the artist name ignoring case. *(my call)*

## A. MusicBrainz is gone

- **REQ-WIKI-01** The app SHALL make no request to MusicBrainz or Cover Art Archive.
- **REQ-WIKI-02** The artist page SHALL show no releases list. The description from Wikidata stays.
- **REQ-WIKI-03** Existing data is edited in place: stored MusicBrainz identities of songs and artists and stored release IDs are cleared. No song or artist row is deleted or recreated; names, links and pictures are kept. Songs that had a MusicBrainz identity get an editable Title and Artist.

## B. Artist name suggestions (artist page, add mode)

- **REQ-WIKI-04** Local artists come first, then music acts from Wikidata, each with the label "Wikidata" and its description. Artists already in the library are not repeated. The minimum length, debounce, timeout and offline messages stay as today.
- **REQ-WIKI-05** WHEN a Wikidata artist is picked and the name is saved unchanged, the artist stores that Wikidata ID. A changed name stores none. (Replaces REQ-SFT-49 and the identity sentence of REQ-PIC-37.)

## C. The artist photo

- **REQ-WIKI-06** A photo is the Commons picture of the artist's Wikidata entry. No licence information → no photo.
- **REQ-WIKI-07** The photo is looked up for an artist with no picture: after a Save (song or artist) that creates the artist or gives a song that artist, and when the artist page opens. The stored Wikidata ID is used; without one, the automatic match. Failure is silent and never blocks Save.
- **REQ-WIKI-08** A found photo becomes the artist's picture, with its author, licence and licence link stored. A picture the user uploaded is never replaced.
- **REQ-WIKI-09** An ID already used by another artist is not assigned. *(my call)*
- **REQ-WIKI-10** WHEN the user removes an automatic photo and saves, it is not fetched again for that artist. Uploading a picture still works. *(my call: otherwise a wrong match keeps coming back)*

## D. One image everywhere

- **REQ-WIKI-11** A song shows: its uploaded picture, else its artist's picture, else the note placeholder. Same order in the songs list, the song page and local suggestion rows.
- **REQ-WIKI-12** Online title suggestion rows show the placeholder, never iTunes art. The "Apple Music" label stays.
- **REQ-WIKI-13** In add mode, after an artist is set on the song page (pick, typed or shared), the page shows that artist's picture, or the Commons photo found by the automatic match, before Save. A late answer for a previous artist is ignored.
- **REQ-WIKI-14** WHILE the picture shown on the song or artist page is a Commons photo, its author, licence and licence link show below it. Uploaded pictures and the placeholder show no credit.
- **REQ-WIKI-15** Video rows keep their YouTube thumbnails.

## Out of scope

Venue pictures; iTunes title search; lyrics; a credit screen for lists; legal review.
