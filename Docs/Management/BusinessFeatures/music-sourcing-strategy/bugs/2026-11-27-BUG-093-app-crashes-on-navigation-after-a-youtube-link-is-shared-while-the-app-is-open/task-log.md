# BUG-093 — Task log

## Manual E2E — 2026-12-01, Helder's S23 Ultra over USB — PASSED

- **Build:** debug APK from `deployGoogleDriveDebug.bat`, installed 2026-12-01 21:49. versionName `0.3.0-alpha.0.79`, versionCode 3021 (develop HEAD `4429bd02`). Contains the fix `04f56c92`. Checked in the installed APK's manifest: `MainActivity` launchMode = 2 (`singleTask`).
- **Steps (Helder):**
  1. With the Songs list open, he shared a YouTube video to the app. The app came to the front in the same window and opened the New Song form.
  2. He shared again, about 9 more times, from these places: the Song form in edit mode, the Song form in new mode, the About page and the Songs list.
  3. He went to every flyout item and its forms (Venues, Singers, Artists with the catalog, and the others), then back to Songs.
- **Result:** no crash, and the app never restarted on Venues.
- **Log evidence:** logcat was captured from 21:51 to 23:11.
  - There are 10 `ACTION_SEND` starts to `com.myvocalist/...MainActivity`, from 21:58:35 to 23:10:31.
  - There is no `Start proc` line for `com.myvocalist` and no "process died" line: one process ran through the whole session.
  - There is no `FATAL`, no `AndroidRuntime` line and no `ArgumentNullException`.
- **Verdict:** the root cause is confirmed. With `singleTask`, the share reaches the running instance, and navigation after a share no longer crashes.

### Out of scope — observed during the test
Helder reported several share-flow and form behaviours during this run. These are not BUG-093. They are triaged as separate items:
- the shared video is attached to whichever song form is open;
- the link is saved before Save is tapped;
- the "Similar artist found" sheet appears for an identical name;
- the list image does not match the form image;
- UX points.
