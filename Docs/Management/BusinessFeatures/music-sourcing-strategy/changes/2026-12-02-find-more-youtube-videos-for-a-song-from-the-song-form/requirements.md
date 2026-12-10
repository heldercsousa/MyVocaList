# Requirements — "Find videos" page

Approved by Helder, 2026-12-08. Replaces the "opens outside the app" part of shipped REQ-MSRC-05 for the song form. The Songs list button is unchanged.

## Constraints

- No YouTube API key, from the developer or the user.
- No result list built by the app: the Terms bar automated access, and the Developer Policies bar scraping and undocumented APIs.
- No locks: no field is required to search, and no video is refused for not matching the song.
- The page is independent of the song form, so a later entry point can reuse it.

## Acceptance criteria

| ID | Criterion |
|----|-----------|
| REQ-YTS-01 | "Search on YouTube" in the song form is always enabled and opens the in-app page. The starting search is the title and/or artist already set, plus `karaoke`; with neither, `karaoke` alone. |
| REQ-YTS-02 | The user can change the search text to anything and play videos, with YouTube's own search box and controls. |
| REQ-YTS-03 | With any video open, a bar below the web page offers "Add to song". Nothing is added without that tap. Nothing in the form is filled or changed from the video, apart from the new link row. |
| REQ-YTS-04 | A video already linked or pending shows "Added", so the same link is not listed twice. |
| REQ-YTS-05 | (Helder 2026-12-10, replaces the 2026-12-09 deferral) When a video is open and YouTube refuses its details (oEmbed HTTP 401), the bar warns "This video may not play inside the app". "Add to song" stays available. No warning when the check cannot be made (offline, other error). A late answer for a previous video is ignored. Nothing about it is stored, and results are not filtered. Playing outside the app is not offered (not forbidden for the user). |
| REQ-YTS-06 | Adding keeps the user on the page, so several videos can be added. Added videos are pending rows in the form until Save. |
| REQ-YTS-07 | Android Back goes back inside the web page first, then returns to the form. The arrow in the top bar returns to the form at once. The form's unsaved entries are intact. |
| REQ-YTS-08 | Links that would leave for the YouTube app (`intent:`, `vnd.youtube:`) are blocked. |
| REQ-YTS-09 | Offline or load failure shows an empty state with Retry. |
| REQ-YTS-10 | A video row whose details cannot be fetched (not yet saved, or saved) shows YouTube's thumbnail for the video and the text "YouTube video", never the video id. Applies to picked and pasted links. Replaces "the row falls back to the video id" of shipped REQ-MSRC-14 (Helder 2026-12-10). |

## Out of scope

- Searching from outside the song form (for example a host searching from the queue).
- Creating song data from a video.
- Hiding or marking linked videos inside YouTube's results.

## Open, decided separately

- Stored metadata: REQ-MSRC-07 says video title and thumbnail are never stored; the later REQ-MSRC-14 stores both. Videos added here follow the current behavior (REQ-MSRC-14) until Helder decides.
- Showing youtube.com in a WebView: no clause found that allows or forbids it. Part of the legal review item (2026-11-28).
