# Tasks — "Find videos" page

- [x] T1 Spike on the phone (throwaway code, half-day time box) → `findings.md`, then **stop for Helder**. Failure to detect the address change goes back to Helder.
- [ ] T1b Research, no code (Helder 2026-12-09): does a YouTube Premium subscription (no ads on YouTube web pages) carry into the app? Systematic: (1) YouTube Help + IFrame/Developer docs + Developer Policies on Premium and embedded players, with quotes and URLs; (2) phone test on the spike build, signed in to a Premium account vs signed out, both in the search page and in the IFrame player (REQ-MSRC-07), noting ads, sign-in prompts and whether the WebView keeps the login; (3) record in `findings.md`, marking what stays unverified. Read-only for the app; Helder supplies the Premium test account. Does not block T2.
- [x] T2 Logic, test first: address evaluation service, search text with missing parts (REQ-YTS-01, 04) — depends T1
- [x] T3 Page, view model, platform handlers, route, DI, including the bar's "Added" states (REQ-YTS-02 to 09, except the deferred 05) — depends T2
- [x] T4 Song form: navigate to the page with the linked and pending ids, receive the picked video, keep form entries on return, remove `CanLaunchYouTubeSearch` (REQ-YTS-01, 03, 04, 06, 07; see `design.md` § Rules for the song form) — depends T3
- [ ] T5 Phone E2E and task-log traceability matrix — depends T4
- [x] T6 Top-bar arrow leaves the page at once; Android Back keeps walking the web history (REQ-YTS-07) — depends T3
- [x] T7 Video row without details shows YouTube's thumbnail and "YouTube video", never the id, test first (REQ-YTS-10) — depends T4
- [~] T8 Warning in the "Find videos" bar when YouTube refuses the open video's details, test first (REQ-YTS-05) — depends T3
