# Requirements — Drop MusicBrainz, one song image source

Decisions (Helder, 2026-12-10): abandon MusicBrainz; free sources only; Wikimedia Commons artist photo or a placeholder; Wikidata name search for online artist suggestions; own uploads stay first; no iTunes art; YouTube thumbnails stay on video rows; credit on the song and artist pages, not in lists. Items marked *(my call)* were not discussed: correct them at review.

"Music act" = a Wikidata search result whose English description contains one of: band, singer, musician, group, duo, trio, quartet, rapper, songwriter, composer, orchestra, ensemble, and none of: album, discography, song, single (whole words). "Automatic match" = the first music act, in Wikidata's order, whose label or matched alias equals the artist name ignoring case. *(my call)*

## A. MusicBrainz is gone

- **REQ-WIKI-01** The app SHALL make no request to MusicBrainz or Cover Art Archive.
- **REQ-WIKI-02** The artist page SHALL show no releases list. The description from Wikidata stays, in English only; with no English description, none is shown.
- **REQ-WIKI-03** Existing data is edited in place: stored MusicBrainz identities of songs and artists and stored release IDs are cleared. No song or artist row is deleted or recreated; names, links and pictures are kept. Songs that had a MusicBrainz identity get an editable Title and Artist.

## B. Artist name suggestions (artist page, add mode)

- **REQ-WIKI-04** Local artists come first, then music acts from Wikidata, each with the label "Wikidata" and its description. Artists already in the library are not repeated. The minimum length, debounce, timeout and offline messages stay as today.
- **REQ-WIKI-05** WHEN a Wikidata artist is picked and the name is saved unchanged, the artist stores that Wikidata ID. A changed name stores none. (Replaces REQ-SFT-49 and the identity sentence of REQ-PIC-37.)

## C. The artist photo

- **REQ-WIKI-06** A photo is the Commons picture of the artist's Wikidata entry. No licence information → no photo.
- **REQ-WIKI-07** The photo is looked up for an artist with no picture: after a Save (song or artist) that creates the artist or gives a song that artist, and when the artist page opens. The stored Wikidata ID is used; without one, the automatic match. Save returns without waiting for the lookup; the photo appears the next time a screen loads. A failure never blocks Save and is silent after Save; on the artist page the message of REQ-MSRC-10 stays. *(my call on the message)*
- **REQ-WIKI-08** A found photo becomes the artist's picture, with its author, licence and licence link stored. A picture the user uploaded is never replaced. Any other change of the artist's picture (upload, removal) clears the stored author, licence and link.
- **REQ-WIKI-09** An ID found by the automatic match is stored on the artist. IF another artist already uses that ID, this artist is saved without it and gets no photo. The artist page description uses the stored ID, else the automatic match. *(my call)*
- **REQ-WIKI-10** WHEN the user removes an automatic photo and saves, it is not fetched again for that artist. Uploading a picture still works. *(my call: otherwise a wrong match keeps coming back)*

## D. One image everywhere

- **REQ-WIKI-11** A song shows: its uploaded picture, else its artist's picture, else the note placeholder. Same order in the songs list, the song page and local suggestion rows.
- **REQ-WIKI-12** Online title suggestion rows show the placeholder, never iTunes art. The "Apple Music" label stays.
- **REQ-WIKI-13** WHEN an artist is set on the song page (add or edit mode: picked, shared, or typed and the field loses focus) or typed or picked on the artist page in add mode, the page shows that artist's picture, or the Commons photo of its ID or automatic match, before Save. The preview only displays; storing happens by REQ-WIKI-07 and 08. A late answer for a previous artist is ignored. An uploaded picture is shown instead of any preview.
- **REQ-WIKI-14** WHILE the picture shown on the song or artist page is a Commons photo, its author, licence and licence link show below it. Uploaded pictures and the placeholder show no credit.
- **REQ-WIKI-15** Video rows keep their YouTube thumbnails.

## Decided at planning *(my calls, under Helder's advance authorisation of 2026-12-10)*

- Renaming an artist keeps its stored Wikidata ID and its removed-photo mark, as the code does today.
- On the artist page a typed name is previewed when the field loses focus or a suggestion is picked.
- A previewed photo cannot be refused before Save; it can be removed afterwards (REQ-WIKI-10).
- REQ-WIKI-09 applies to every automatic match that is stored for an existing artist, also one found only for the description.
- An artist preset on the song page by navigation counts as set (REQ-WIKI-13).
- **REQ-WIKI-16** Song pictures stored as web addresses (iTunes or Cover Art Archive art) are cleared by the migration; uploaded pictures are kept. This narrows "pictures are kept" in REQ-WIKI-03.
- A photo adopted before this change has no stored credit; removing it is treated as removing an upload, so it may be fetched again.

## Out of scope

Venue pictures; iTunes title search; lyrics; a credit screen for lists; legal review.
