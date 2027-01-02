# Physical-device debugging log

This log records each debugging session on Helder's own phone over USB, newest first.

## Hardware

| Date | Event |
|------|-------|
| 2026-11-28 | Helder bought a USB data cable, so the phone can now be debugged directly. Before this, test builds reached the phone only as APKs uploaded to Google Drive. The cable was first used the same day, 2026-11-28 (first session below). |

- **Connection:** every session in this log ran with the phone connected **by the USB cable** to Helder's **Acer notebook**, the machine running Visual Studio, adb and Claude Code. No session used wireless debugging.
- **Phone:** Samsung Galaxy S23 Ultra.
- **adb:** `C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe`, version 37.0.1.

## Sessions

### 2027-01-02, about 16:30-16:35 — Claude checks BUG-116, BUG-119 and BUG-120

- **Connection:** the phone was connected by the USB cable.
- **Build on the phone:** `0.3.0-alpha.0.381` (debug), installed over `.379`; the data was kept.
- **Method:** Claude drove the app with `adb shell input`, `uiautomator dump` and screenshots, on the test event QA_Event. Nothing in the queue changed.
- **BUG-116:** pass. After a pick in Add singer, the reopened field is empty and takes typing.
- **BUG-119:** pass. Back closes the Ready-check sheet and stays on the event. In Add singer, Back closes the keyboard, then the sheet, then the page.
- **BUG-120:** pass. The Ready box and its label are clearly visible, and the box appears once in the accessibility tree. TalkBack speech was not tested.
- **Rest of UX review finding 2 (T-068):** reproduced. With "qa" typed and three matches, 155 px are free between the field and the keyboard, and the menu is 472 px high, so it opens above the field, over the title and Cancel.
- No crash in `logcat`.

### 2027-01-02, about 17:00-17:25 — Claude checks the queue tasks T-065 to T-068

- **Connection:** the phone was connected by the USB cable.
- **Build on the phone:** `0.3.0-alpha.0.393` (debug), installed over `.381`; installed again with the fixes of 8ce7beb5 under the same version number. The data was kept.
- **Result:** pass; details in `queue-management/task-log.md` section 10. Two small defects were found, fixed and rechecked.
- **Data:** the singer "QA Maria Aparecida dos Santos Albuquerque" was added to QA_Event, and QA Cy is now singing.
- **Driving hint:** while a singer's timer runs, `uiautomator dump` fails and an old dump may be read instead. Use screenshots.
- No crash in `logcat`.

### 2026-12-13, ending about 04:42 — Claude runs the pending share and unsaved-changes tests

- **Connection:** the phone was connected by the USB cable.
- **Build on the phone:** `0.3.0-alpha.0.184`.
- **Method:** Claude drove the app and YouTube with `adb shell input` and screenshots, and read the app log with `run-as`. It never tapped Save.
- **Unsaved-changes guard (group F):**
  - Edit Singer: pass.
  - Edit Artist: pass.
  - Edit Song: the sheet, *Keep editing* and *Discard* pass. **Fail:** with the keyboard open the page pans up, the top bar (back, Save) goes off screen, and scrolling does not bring it back.
- **Share from YouTube (group E):**
  - A share that opens a New Song form fills title, artist and link (Punk Media *Enter Sandman*). No song image, as in BUG-099 (won't fix for shares).
  - A share with Beat It's form open and a video that does not match opens a New Song and says "Video added. Tap Save to keep it."
  - A video already saved on Beat It, shared with **no form open**: Beat It's form opens and no duplicate is added, but **no message appears**. The same share with the form **already open** scrolls to "This URL is already added." Cause not investigated.
  - A "Title - Artist" video (EdKara *Beat It - Michael Jackson Karaoke*) gives title "Michael Jackson 【No Guide Melody】" and artist "Beat It": the two are swapped.
  - Vocal Hero *Metallica – Enter Sandman* keeps "🎤 ⚡Rock 90's" in the title, so the existing song was not opened.
  - A video that cannot be embedded (KaraFun *Patience*, oEmbed 401) gives an empty title and artist, with no warning that it will not play in the app.
- **Not run:** the share that needs a Save tap (E3).

### 2026-12-02, about 09:55–10:05 — Claude drives the app on the phone (share flow)

- **Connection:** the phone was connected by the USB cable to the Acer notebook. adb listed it, then the connection fell back to "device still authorizing" until Helder set *always trust this device* on the phone.
- **Build on the phone:** `0.3.0-alpha.0.87` (versionCode 3029), the debug APK Helder installed at 09:32.
- **Method:** Helder asked that Claude run the test itself instead of giving him manual steps. Claude did everything over the cable:
  - It found the app's share entry point with `dumpsys package` (MainActivity, `android.intent.action.SEND`, `text/plain`).
  - It sent the same share intent that YouTube sends, with the video URL (`adb shell am start`).
  - It read the screen with `uiautomator dump`, tapped with `adb shell input tap`, and took screenshots, with `logcat` recording all the time.
  - It never tapped Save, so the test wrote nothing to the database.
- **Reproduced:**
  1. After *Leave* on the unsaved-changes sheet, the song form still shows the old data (stale form). Registered later the same day as BUG-101 (Major).
  2. Sharing *Thriller* (`Z85lxckrtzg`) fills the form with the wrong artist and no image. The root cause was then found in `SharedVideoService.PrefillAsync` (MusicBrainz first hit). The fix is spec'd in REQ-MSRC-25..30, awaiting Helder's approval.
- BUG-094/095 phone tests 1 and 2b were **not** done in this session.

### 2026-12-01, about 21:51 — installed version check (BUG-093)

- **Connection:** the phone was connected by the USB cable to the Acer notebook.
- `dumpsys package` showed `0.3.0-alpha.0.79` (versionCode 3021), installed at 21:49 by Helder from the debug APK of `deployGoogleDriveDebug.bat`.
- The installed APK was pulled with `adb pull`. Its manifest has `launchMode` singleTask on the main activity, which is the BUG-093 fix.
- `logcat` was recorded while Helder ran the share test by hand.
- This version is lower than the `.236` installed on 2026-11-28. Helder flagged that a lower version replacing a higher one is critical in production; later analysis showed the versionCode went up (3013 → 3021) and only the version name went down. Registered 2026-12-02 as the change "Version name never goes below an earlier build" (`app-versioning`).

### 2026-11-28 — first connection over the new cable

- Windows sees the phone over the new cable as these devices:
  - `SAMSUNG Mobile USB Composite Device`
  - `SAMSUNG Mobile USB Modem`
  - the phone itself (MTP)
- This confirms the cable carries data, not only power.
- **The phone is not listed by `adb devices`**, even after an adb server restart. Only `emulator-5554` is listed, and Windows shows no ADB interface for the phone.
- Likely cause: *USB debugging* is off on the phone.
- To turn it on, on the phone:
  1. Go to *Settings → About phone → Software information* and tap *Build number* 7 times to unlock the developer options.
  2. Go to *Settings → Developer options* and turn on *USB debugging*.
  3. Reconnect the cable and accept the "Allow USB debugging?" prompt for this PC.
- Helder turned on USB debugging. adb then listed the phone (SM-S918B, Android 17 / SDK 37). Commands target it with `adb -s <serial>`, because the emulator is connected too.

#### Test run, about 23:04–23:07

1. **Install.** The debug APK built from commit `70dd7fd6` was installed with `adb install -r`.
   - The version went from 0.3.0-alpha.0.230 to 0.3.0-alpha.0.236.
   - The app's data was kept, because both builds are signed with this machine's debug key.
2. **Cold start.**
   - `am start -W` reported TotalTime 3674 ms. This was a debug build on its first launch after install, so it says nothing about release speed.
   - The log showed no ANR, no FATAL and no app exception.
   - The Venues list loaded with its data. The cold-start ANR on Venues did **not** happen on this run, which is one run only and not proof that it is gone.
   - Choreographer logged "Skipped 88 frames" and "Skipped 48 frames" during start-up: work on the main thread.
3. **Song title suggestions (iTunes).** On Songs → New Song, the title "dont cry" was typed into the Title field.
   - The app log shows one iTunes request at 23:06:32.096 and the result at 23:06:33.118: 24 rows from iTunes, 0 matched the library, 5 suggestions shown.
   - The list showed *Don't Cry — Guns N' Roses · Use Your Illusion* first, followed by J Dilla, J Truth, Prod. Dior and CRASPORE, all with cover art and the "Apple Music" label.
   - "Skipped 40 frames" was logged right after the list appeared.
4. **Loading indicator (REQ-ITS-07) — not confirmed.** Five screenshots taken from 0.4 s to 1.8 s after typing showed neither the indicator nor the list. Their exact time relative to the request is not known, so this run neither confirms nor rules out the indicator. It needs a check by eye on the phone, or a screen recording (`adb shell screenrecord`).

#### Screen recording of the loading indicator, about 23:22

- Recorded the phone screen (`adb shell screenrecord`, 8 s) while "patience" was typed in the Title field; frames extracted with ffmpeg at 5 fps.
- The app log shows the iTunes search took about 1.2 s (23:22:28.600 → 23:22:29.796).
- Between the typed text and the suggestion list there are about 1.8 s of frames. In all of them the right end of the field shows only the clear (X) icon; **no loading indicator is visible**.
- Conclusion: on the phone, the loading indicator (REQ-ITS-07) does not appear. The cause is not investigated yet; it is recorded in the iTunes change task-log.

### 2026-12-22 — queue-management device checks

Galaxy S23 Ultra, debug build 0.3.0-alpha.0.352 (develop after T-061..T-063 and cleanup), installed with `dotnet build -t:Install -p:AdbTarget=-d`. The tests ran over the USB cable. The phone uses a density override of 420, so dp = px × 160 / 420.

- **Queue first open:** no ANR and no FATAL in two cold runs. The main thread blocks for about 2.6 s after tapping Queue (Choreographer "Skipped 159–163 frames"; HWUI "Davey" of 1392 ms on one run).
- **REQ-QUEUE-44 touch targets.** Four targets are below 48 dp:
  - Remove swipe button: 4×56 dp, clipped.
  - Ready checkbox on a row: 48×40.
  - Live-screen overflow button: 40×48.
  - Done/Absent group expanders: 40×22.
  - Everything else measured is ≥48 dp: back arrow, bottom-bar Undo and Add singer, FAB, Absent swipe, both sheets' buttons, card buttons.
- **T-063 Remove:** it works (feedback "QA Cy removed"; Undo restores the row), but only through the 4 dp sliver at the screen edge. The swipe panel is sized for one button.
- **T-061:** after a manual Start singer, Undo is dimmed and the singer stays on stage. PASS.
- **T-062:** Finish and Absent in the performance view both return to the live screen with the Ready-check sheet open for the next unready singer. PASS.
- **Other observations:**
  - The Up Next rows render solid purple.
  - uiautomator cannot dump while a stage timer ticks.
  - A Samsung Account "Policies updated" screen interrupted singer adds three times; each time it was dismissed with Back and nothing was accepted.
- **Test data left on the phone:** event "QA_Event" with singers QA Ana, QA Ben and QA Cy.
- **Re-check after T-064**, debug 0.3.0-alpha.0.354, over the USB cable:
  - Swipe buttons: swiping a Waiting row shows Absent 96×56, Remove 96×56 and Move to end 120×56 dp, all fully visible. The swipe must start inside the row: a swipe from the right screen edge triggers Android's back gesture and reveals nothing.
  - Ready checkbox: 48×48 dp.
  - Done and Absent headers: 48 dp tall. The Syncfusion chevron inside each header is 40 dp wide.
  - Rows 1–3 keep their highlighted fill, as REQ-QUEUE-13 requires.
  - The "More options" toolbar button is still 40×48. It is the platform toolbar's own button.

### 2027-01-01, about 20:09–20:18 — UX review of the queue screens (Q2)

Galaxy S23 Ultra, debug build 0.3.0-alpha.0.357 installed over 0.3.0-alpha.0.354. The session ran over the USB cable; Claude drove the app over adb.

- **Result:** `Docs/Management/BusinessFeatures/queue-management/changes/2026-12-30-q2-ux-critique-of-the-queue-screens/ux-review.md`.
- **BUG-116:** reproduced with its exact steps. It did not occur after closing the sheet with Cancel.
- **Data:** the app database was backed up, replaced by a copy with invented events, and restored afterwards (checksum verified; the app opened with it). The first copy attempt failed and left the app with an empty database for about a minute; the backup was not affected.
- No crash of the app was found in the crash log.

### 2027-01-01 20:22 to 2027-01-02 02:30 — input fields, MD3 changes and keyboard (F2, F3, BUG-105)

Galaxy S23 Ultra over the USB cable; Claude drove the app over adb. Builds 0.3.0-alpha.0.357 (stopped early: the phone was in use), .364 and .371.

- **Result:** in the items `f2-…`, `f3-…`, `search-bar-follows-md3-margin-and-colour`, `floating-toolbar-uses-the-md3-vibrant-colour-roles` and `all-full-screen-forms-save-from-the-top-app-bar`.
- **BUG-105:** fixed. **BUG-115:** confirmed with "Bohemian Rhapsody".
- **Found and fixed during the session:** the suggestion menu covered the field after the keyboard fix; the keyboard covered the selection toolbar; a pressed colour stayed on the toolbar buttons.
- **Data:** the app database was restored to its state of 2027-01-01 21:45. The phone had been used in between, so entries made in the app after that time were lost; the app's automatic backup of 01:18 may still hold them.
- **Driving hint:** `keyevent 66` is a hardware Enter: it moves the focus and greys the list. Tap the on-screen key instead. Swipes that start in the top 100 px open the notification shade.

### 2027-01-02, about 02:35 to 02:55 — recheck of the Q2 findings

Galaxy S23 Ultra over the USB cable, debug build 0.3.0-alpha.0.371; Claude drove the app over adb.

- **Result:** `queue-management/changes/2026-12-30-q2-ux-critique-of-the-queue-screens/README.md § Recheck`. Findings 2 and 20 are resolved; BUG-116, BUG-119 and BUG-120 were seen.
- **Data:** the singer "QA Ben" was added to the test event "QA_Event". Nothing else was changed.

### 2027-01-02, about 04:13 — install only (BUG-116, BUG-119, BUG-120)

Galaxy S23 Ultra over the USB cable, debug build 0.3.0-alpha.0.379 installed over .371. The phone was locked, so nothing was checked on it. The checks ran on an emulator instead: `queue-management/task-log.md` section 9.
