# Tasks — "Find videos" page

- [~] T1 Spike on the phone (throwaway code, half-day time box) → `findings.md`, then **stop for Helder**. Failure to detect the address change goes back to Helder.
- [ ] T2 Logic, test first: address evaluation service, oEmbed "not embeddable" result, search text with missing parts (REQ-YTS-01, 04, 05) — depends T1
- [ ] T3 Page, view model, platform handlers, route, DI, including the bar's "Added" and "Can't be played in the app" states (REQ-YTS-02 to 09) — depends T2
- [ ] T4 Song form: navigate to the page with the linked and pending ids, receive the picked video, keep form entries on return, remove `CanLaunchYouTubeSearch` (REQ-YTS-01, 03, 04, 06, 07; see `design.md` § Rules for the song form) — depends T3
- [ ] T5 Phone E2E and task-log traceability matrix — depends T4
