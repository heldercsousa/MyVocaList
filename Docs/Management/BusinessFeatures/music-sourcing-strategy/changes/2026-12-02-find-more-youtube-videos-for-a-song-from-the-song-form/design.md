# Design — "Find videos" page

## Page

`YouTubeSearchPage` (`UI/Pages/Songs/`) with `YouTubeSearchViewModel` (`UI/ViewModels/`), `SafeAreaEdges="All"`. Rows: small app bar · WebView (YouTube's mobile search page) · bottom bar. The bar is its own grid row, never over the web page. `EmptyState` with Retry replaces the web page on load failure (REQ-YTS-09). No script is injected into YouTube's pages and their content is not read; the app reads only the address.

## Contract with the caller

- Query in: request id, starting search text, ids already linked or pending.
- Message out, one per tap: `YouTubeVideoPickedMessage(requestId, videoId)`. The id is the only data returned.
- The page knows nothing about songs. After sending, it marks the id as added.

`SongFormViewModel` handles only messages with its own request id and adds the link through the existing `BufferUrlAsync`, so duplicate checks and Save are unchanged. It does not call `PrefillFromVideoAsync`. `LaunchYouTubeSearch` navigates to the new route; `CanLaunchYouTubeSearch` is removed.

Rules for the song form:

- A picked video never touches `PasteUrlInput`: text left in the paste field stays. `AddFromPasteAsync` is not used, and `BufferUrlAsync` must not clear the field for a pick.
- The message subscription stays active while the form is covered by the search page. It is not tied to `OnAppearing` / `OnDisappearing`.
- Returning to the form must not reset what the user changed. `OnAppearing` runs `InitializeArtistField()`, which restores the navigation artist; this needs a fix and a regression test (REQ-YTS-07).
- The starting search uses the artist currently in the form, not `ArtistName`, which only comes from navigation (REQ-YTS-01).

> **Spec updated [2026-12-10]:** the navigation artist is applied once per form. The `songTitle` query is accepted only before the form first appears, because Shell can apply the query again when the search page pops (to confirm on the phone). A pick leaves the paste field and its error untouched; a duplicate pick shows the existing "already added" error. <!-- impl decision: T4 -->

> **Spec updated [2026-12-10]:** route `Routes.YouTubeSearch` with query `requestId`, `q` (starting search text, URL-escaped by the caller; blank searches `karaoke`) and `added` (comma-separated video ids). The Shell navigation bar is the small app bar, titled "Find videos". Every link scheme other than `http`, `https`, `about`, `data` and `blob` is blocked. <!-- impl decision: T3 -->

## Address changes

YouTube's mobile site changes address without a full page load, so MAUI's `Navigating` event is not expected to fire. Android: `doUpdateVisitedHistory` in a WebView client derived from the MAUI one. iOS: observe the `URL` property of `WKWebView` (written, not verified: no device). Android confirmed by the spike (`findings.md`).

- The same address can arrive twice; evaluating it again changes nothing.
- The video id comes only from the page address, never from a blocked `intent:` link.
- Back uses the native Android `CanGoBack` / `GoBack`; MAUI's `WebView.CanGoBack` is unreliable here.

## Logic (Services, Domain)

- A service evaluates an address against the added ids: `NoVideo`, `CanAdd` or `AlreadyAdded`. The id comes from `YouTubeLinkRules`. A late answer for a previous video is ignored.
- Embed warning (REQ-YTS-05, 2026-12-10): the view model asks the oEmbed client about the open video, off the UI thread. The client must tell "refused" (HTTP 401) apart from other failures; existing callers keep their behavior. The answer is applied only if the same video is still open. The address service stays synchronous.

> **Spec updated [2026-12-10]:** `IYouTubeOEmbedClient.IsRefusedAsync(videoId)` is true only for HTTP 401. The view model asks once each time the open video changes; the warning is a line of text above "Add to song" in the bar. <!-- impl decision: T8 -->
- `YouTubeSearchLinkRules` accepts a missing title and/or artist (REQ-YTS-01).

> **Spec updated [2026-12-10]:** `IYouTubeAddressService.Evaluate(address, addedVideoIds)` returns `YouTubeAddressEvaluation(Status, VideoId)`; it is synchronous and stateless, so no late answer can occur inside it (the embed check that made answers asynchronous is deferred). <!-- impl decision: T2 -->

## Rows without details

> **Spec updated [2026-12-10]:** REQ-YTS-10 is resolved in `SongKaraokeUrlDto` (`DisplayTitle`, `DisplayThumbnailUrl`, `DefaultThumbnailUrl`), which also supplies the thumbnail stored by Save and by Undo re-add. "YouTube video" is never stored, so untitled rows are still looked up again. <!-- impl decision: T7 -->

## Tests

Level A: the evaluating service (each result, offline) and the view models (add, duplicate, message with another request id). Level B: search text (title only, artist only, both, neither). Platform handlers and Back are verified on the phone.
