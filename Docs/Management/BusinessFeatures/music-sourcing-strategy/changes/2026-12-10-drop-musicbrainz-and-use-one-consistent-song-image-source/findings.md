# Findings — song image sources (2026-12-10)

Question: which source's terms allow one image per song, stored as a URL on the device and shown in a possibly paid app? Read through a page-summarising fetch tool: re-check any quote before relying on it. Not a legal opinion.

| Source | Result |
|---|---|
| [Spotify](https://developer.spotify.com/terms) | Forbids storing content or building databases |
| [Apple MusicKit](https://developer.apple.com/support/terms/apple-developer-program-license-agreement/) / [iTunes](https://performance-partners.apple.com/search-api) | Art only with playback/playlists, or as store promotion with a badge |
| [Deezer](https://developers.deezer.com/termsofuse) | No revenue without written agreement; no local copy |
| [YouTube API](https://developers.google.com/youtube/terms/developer-policies) | Video thumbnails: display allowed with conditions, 30-day refresh, API key; use as a song cover not addressed |
| [TheAudioDB](https://www.theaudiodb.com/docs_terms_of_use.php) | API terms allow apps on a paid plan (€8 or €20/month); nothing read shows labels licensed the covers |
| [Wikimedia Commons](https://commons.wikimedia.org/wiki/Commons:Reusing_content_outside_Wikimedia) | Allowed per file licence with credit; mostly artist photos, gaps |
| [Music Story](https://music-story.com/en/for-music-services) | Vendor claims label-licensed artwork by API; price on request; commercial uses need approval |
| Amazon PA-API, SoundCloud, Jamendo | Forbid storing, or need a licence |
| Musixmatch | Official terms not readable. Third-party pages only: free plan non-commercial, commercial needs a paid licence; nothing found about cover art rights |
| Last.fm, Discogs, Fanart.tv, Genius, Gracenote, TIDAL | Terms not readable |
| KKBOX, Napster, LyricFind, Xperi, 7digital, Songstats, Soundcharts | Developer terms not found or not read |

Cover Art Archive is looked up by MusicBrainz ID only, so it goes with MusicBrainz.

API permission is separate from copyright in the image: a cover normally belongs to the label.

## Wikimedia Commons coverage test (2026-12-10)

Method: 37 well-known artist names (18 international, 19 Brazilian) → Wikidata name search → first hit described as a music act → its main photo (P18) → licence from Commons. No MusicBrainz involved.

| | International | Brazilian | Total |
|---|---|---|---|
| Right act matched | 18 | 19 | 37 |
| With a photo | 18 | 18 | 36 |

- No photo: Legião Urbana.
- The first run had 35: the matching rule missed "quartet" (ABBA) and accepted an album (Legião Urbana). Counts are after fixing the rule for those two; an app would need the same care.
- Licences of the 36 photos: 18 CC BY-SA, 13 CC BY, 5 public domain. 31 of 36 therefore need a visible credit. 2 are flagged for personality rights (Evanescence, Belo).
- Limits: matches judged by Wikidata description only; photos not viewed (age, framing, quality unknown); famous names are the best case, so a real catalog will have more gaps.

## The spec's matching rule (2026-12-10)

Re-run with the exact rule in `requirements.md` (word list, album/song exclusion, name equal to label or alias): 37 of 37. A run just before gave 36 (Metallica missed); it matched alone and in the repeat. Cause unknown.
