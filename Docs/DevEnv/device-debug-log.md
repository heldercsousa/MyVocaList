# Physical-device debugging log

This log records each debugging session on Helder's own phone over USB, newest first.

## Hardware

| Date | Event |
|------|-------|
| 2026-11-28 | Helder bought a USB data cable, so the phone can now be debugged directly. Before this, test builds reached the phone only as APKs uploaded to Google Drive. |

- **Phone:** Samsung Galaxy S23 Ultra ("S23 Ultra de Artworkmaniac"), USB `VID_04E8&PID_6860`.
- **adb:** `C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe`, version 37.0.1.

## Sessions

### 2026-11-28 — first connection over the new cable

- Windows sees the phone over the new cable as these devices:
  - `SAMSUNG Mobile USB Composite Device`
  - `SAMSUNG Mobile USB Modem`
  - `S23 Ultra de Artworkmaniac` (MTP)
- This confirms the cable carries data, not only power.
- **The phone is not listed by `adb devices`**, even after an adb server restart. Only `emulator-5554` is listed, and Windows shows no ADB interface for the phone.
- Likely cause: *USB debugging* is off on the phone.
- To turn it on, on the phone:
  1. Go to *Settings → About phone → Software information* and tap *Build number* 7 times to unlock the developer options.
  2. Go to *Settings → Developer options* and turn on *USB debugging*.
  3. Reconnect the cable and accept the "Allow USB debugging?" prompt for this PC.
- Helder turned on USB debugging. adb then listed the phone as `RQCW102HSKF` (SM-S918B, Android 17 / SDK 37). Commands target it with `adb -s RQCW102HSKF`, because the emulator is connected too.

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
