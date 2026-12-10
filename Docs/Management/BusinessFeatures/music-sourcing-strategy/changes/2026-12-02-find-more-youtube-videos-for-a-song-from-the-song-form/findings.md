# Findings — T1 spike (2026-12-08, Android emulator API 36)

Throwaway code: branch `worktree-agent-a07cc2b3215aa1312`, commit `e05e184e`. Never merge it. Evidence is the spike agent's report (logcat tag `YTSPIKE`, screenshots).

| Question | Result |
|----------|--------|
| Address change seen | Yes, through `DoUpdateVisitedHistory`, for a result tap and for a related video. MAUI `Navigating` did not fire. Some events arrive twice. Watch addresses carry extra parameters; only `v` identifies the video. |
| Playback | Plays in the page, with ads; the address stays the video's. |
| "Open App" | The `intent:` link was blocked and the page stayed. The link held the previous video's id: never read ids from it. |
| Back | MAUI `WebView.CanGoBack` was wrong (false with history). The native Android `CanGoBack` / `GoBack` works. With the comments panel open, Back goes to the results. |
| Search box | YouTube's own box is easy to use. No app search field needed. Watch pages show a magnifier icon instead. |
| oEmbed | Normal video: 200. Embedding disabled: 401 (3 videos). Nonexistent id: 400. 3 of 11 karaoke videos checked were disabled. |
| Layout | With the keyboard open, a label below the WebView was not visible despite `SafeAreaEdges="All"`. |

Seen once: returning to the song form refocused the title field and opened the keyboard.

## Not verified

Physical phone, consent screen (none appeared), iOS, private videos on oEmbed.

## Phone check by Helder (2026-12-10, Galaxy S23 Ultra, same spike build)

| Check | Result |
|-------|--------|
| Consent screen | None appeared. |
| Changing the search | Easy with YouTube's own box (not noticed at first). |
| Playback, related video | Work. The address change was logged for each video. Ads: shown in the search page (account without Premium). |
| "Abrir app" | Nothing happens. Log shows the `intent:` link blocked; it carried the previous video's id. |
| Back | Closes the comments panel, then walks the web history, then returns to the form. Native and MAUI `CanGoBack` agreed here (they did not on the emulator: keep the native one). |
| Return to the form | No keyboard until a field was focused. |
| Label below the page | Visible. The keyboard-open case was not reported. |

Still not verified: ads in the IFrame player (REQ-MSRC-07), keyboard-open layout, iOS, consent screen, Premium (T1b).

## Phone test of the built feature by Helder (2026-12-10, S23 Ultra, 0.3.0-alpha.0.113)

Passed: search text empty and filled, "Add to song", second video, "Added" on reopen, both rows listed after return, Android Back, keyboard-open layout. The enabled video played in the app's player with no ads (one video, account without Premium).

| Failed or differing | Cause (database, log and code checked) |
|---------------------|----------------------------------------|
| Top-bar arrow walked the web history | The Shell arrow reaches `OnBackButtonPressed`, which walks the history. Fix: T6. |
| Embed-disabled video listed with no title and no image; image appeared after Save | oEmbed answered 401. `SongService` stores a thumbnail built from the video id at Save; the pending row has no such fallback. Awaits Helder. |
| After Save and reopen the song image was the one in the Songs list | iTunes artwork is display-only (REQ-ITS-10) and the MusicBrainz id lookup got HTTP 503, so no cover id was stored and the artist image is used. Awaits Helder. |
