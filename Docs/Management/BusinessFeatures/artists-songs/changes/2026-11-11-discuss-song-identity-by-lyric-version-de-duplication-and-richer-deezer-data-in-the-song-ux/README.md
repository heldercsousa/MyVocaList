---
id: discuss-song-identity-by-lyric-version-de-duplication-and-richer-deezer-data-in-the-song-ux
title: "Discuss: song identity by lyric, version de-duplication and richer online song data"
status: 💡 Pending
target: 2026-11-11
section: BusinessFeatures
parent: artists-songs
goal: "Decide whether versions of one song (live, remaster, featured artist) should count as one record keyed on lyric, hide near-duplicate online versions, and use cover art in lists and forms. Gate: discussion with Helder first; nothing designed or built before it."
kind: change
---

# Discuss: song identity by lyric, version de-duplication and richer online song data

Decide whether versions of one song (live, remaster, featured artist) should count as one record keyed on lyric, hide near-duplicate online versions, and use cover art in lists and forms. Gate: discussion with Helder first; nothing designed or built before it.

**Update 2026-12-12:** Deezer was dropped; the details below were observed with Deezer and are kept as history. Current sources: [data sources](../../../../data-sources/README.md). To consider beyond them: [song metadata from YouTube, possibly through a YouTube MCP server](../../../../data-sources/videos.md).


## Origin
Helder, 2026-11-11, device-testing SFT 5.5 (build with the Title-search fix). Recorded here for a later discussion and decision. No design, no code, no spec change before that discussion.

## What was observed on device
- Typing "commando" in New Song > Title lists the local song "Commandi" (Ramones) first, then Deezer rows: the search tolerates a typo. That is the local fuzzy (trigram) match, a baseline of the SFT item, not a Deezer feature.
- Typing "commando ramones" returns rows whose title OR artist matches either word, which Helder found useful. It also returned many versions of one song, all by Ramones, differing only in the version text: "1999 Remaster", plain, "Live at Apollo Centre, Glasgow, Scotland, 12/19/1977", "40th Anniversary Mix", "Sundragon Rough Mix".

## Helder's position and ideas (to discuss)
1. **Versions are noise for MyVocaList.** The lyric is what a singer needs; a live, remastered or remixed version of the same song has the same lyric. Two songs with the same title, artist and lyric need not both exist, whatever their version or featured artists. There is no advantage in persisting 2+ versions with the same lyric.
2. **Hide variant rows in Deezer results.** Find a way to drop Deezer results that are only variations of a song already listed ("Live at...", "Remaster", "Mix", etc.), since they add clutter and no distinction for the user. Unknown whether this can be done reliably or cheaply; Deezer exposes `title_short` and `title_version` (e.g. `title_version: "(Ao Vivo)"`) which may help, but this is unverified.
3. **Smarter song identity.** A later, smarter song form could treat the title as the main title only, ignoring featured artists, live/not-live and version, and include the **lyric** in the uniqueness key, so that same lyric means same song.
4. **Lyric as a full-screen edit.** The lyric entry might move to its own full-screen edit, leaving the song form cleaner.
5. **Several YouTube URLs per song.** A song already allows N YouTube URLs, so different performances or versions of one song can be attached as URLs on a single record instead of being separate songs.
6. **Related existing item:** "Evaluate removing the Song form Version and Featured artists fields" (same folder `changes/2026-11-11-evaluate-removing-...`). This discussion probably decides it.

## More Deezer data that could enrich the UX
Deezer returns, per track, `album.cover_small` (56x56), `cover_medium` (250), `cover_big` (500), `cover_xl` (1000), and `md5_image`; per artist, `picture_small|medium|big|xl`. Ideas from Helder:
- small/medium cover in list items (Songs list, search results, local and Deezer rows);
- medium/big cover in the song form in add and edit modes.
Storage options (local bytes vs URL vs on-demand) are evaluated in the sibling item `changes/2026-11-11-show-deezer-artwork-as-list-item-icons-in-song-and-artist-search-results/`.

## Questions for the discussion
1. What is a song's identity: (artist, main title), (artist, main title, lyric), or something else? What happens to existing records with versions, and to the singer-performance history that hangs off song rows (never recreate rows; see the song-rows-carry-history rule)?
2. How is "main title" derived from a Deezer title: use `title_short` and drop `title_version`, strip "(feat. ...)", "- Live at ...", "- Remastered ..."? What are the false-positive risks (e.g. a real subtitle, "Part II", a different song with a parenthetical)?
3. Is the lyric available at all from Deezer? If not, where does it come from, and can a unique key include a field that is often empty when the song is created?
4. De-duplicating Deezer rows: collapse by (artist, main title) and keep one row, or keep versions but group them? What does a user lose if a wanted version is hidden?
5. Does this change REQ-SFT-35 (plain Deezer query, `Take(5)`) or the duplicate-guard rules in the SFT spec, and does it need a migration?
6. Sequencing against: song-writes-propagate-to-artist-catalog (waits on SFT), the 250-character title limit change (on hold), and the artwork item.

## Helder's answers, 2026-11-11 (same session, after the device test)
These answer the questions above; still to be turned into a spec in a later session, no code before that.
1. **Identity:** title + artist + lyric.
2. **Existing records are kept.** Any singer history attached to them is kept for statistics.
3. **Lyric from Deezer:** if Deezer has a lyric to retrieve, it should be retrieved **automatically when adding** a new song.
   - **When editing:** warn the user about any difference between the retrieved lyric and the stored one, and ask whether to **replace** the stored lyric or **create a new record** with a different title that indicates the version of the lyric. Expected to be rare.
   - **If the lyric does not come from Deezer:** the only source is manual typing. Importing from files is a separate post-MVP item (`../2026-11-11-post-mvp-import-an-artist-s-song-catalog-from-files-pdf-etc/`).
4. **Collapsing Deezer version rows is acceptable.** No audio is used, only the lyric, so audio versions make no difference to MyVocaList. Deezer audio is not tracked. Only **YouTube** URLs carry the version concern, because a singer may want a specific version of the song.
5. **Process:** when a spec is already marked done, the change is a nested `changes/` item under the original, carrying all dev-cycle docs the guidelines require.
6. **250-character title limit:** simpler; handled in its own task (`../2026-11-11-song-title-limit-raised-from-100-to-250-characters/`).
7. **Related items** (Version/Featured fields evaluation, artwork, this one) may be discussed together.

### Open point to verify before any spec
Whether Deezer's public API returns lyrics at all. The track payload seen on 2026-11-11 had no lyric field; this is not confirmed either way. If it does not, the lyric part of the identity key must come from manual entry or file import.

Update 2026-11-16: answer 4 (collapsing Deezer version rows) is taken up by `../2026-11-16-songs-list-searches-title-and-artist-deezer-versions-collapsed-deezer-artist-frozen-lyrics-on-first-open/`. The open point above is answered: the Deezer public API returns no lyrics; LRCLIB is the lyrics source (see `../2026-11-14-song-form-a-deezer-pick-fills-lyrics-when-a-lyrics-match-exists/`).
