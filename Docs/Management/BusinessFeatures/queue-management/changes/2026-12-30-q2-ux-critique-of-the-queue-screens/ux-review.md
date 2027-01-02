# UX review of the queue screens

Date: 2027-01-01. Report only: no code was changed.
Device: Galaxy S23 Ultra over the USB cable, debug build 0.3.0-alpha.0.357, font size 1.0. All singers, songs and events shown are invented.
User: one host at a loud, dim event, one hand free, little time.

## Overall

The one-screen idea works: when the next singer is already marked Ready, finishing one and starting the next takes **one tap**. The trouble starts when something is not ideal: the next singer is not Ready, a name must be typed, or the host presses Back. Those are normal moments of a karaoke night.

## Taps for the main goal: "finish this singer and start the next"

| Situation | Taps | Steps |
|---|---:|---|
| Next singer already Ready | 1 | Finish |
| Not Ready, but standing there | **4** | Finish → Cancel → tick a nearly invisible box → Next singer |
| Not Ready and missing | 2 or more | Finish → Move to end of Next 3; asked again if the following singer is not Ready either |

## Ranked findings

Severity: **Critical** blocks or misleads during an event · **Major** slows every use · **Minor** polish. Effort: S under half a day, M about a day, L several days (rough guesses).

| # | Screen and state | Problem and its effect on the host | Evidence | Severity | Effort | Suggested change |
|---|---|---|---|---|---|---|
| 1 | Any sheet, Back | Back leaves the live event instead of closing the sheet. The host loses the screen mid-show. Breaks REQ-QUEUE-30a for the Ready-check | Seen in Choose a song and Ready-check | Critical | S | Close the open sheet first |
| 2 | Choose a song and Add singer, typing | The keyboard covers the text being typed. In Choose a song it also covers every result; in Add singer, the X that unlocks the field | [keyboard-over-sheets](captures/keyboard-over-sheets.png) | Critical | M | Open these sheets at full height, field at the top, results below it |
| 3 | Up Next, Ready box | The unticked box is almost invisible: **1.04:1** against the purple (3:1 needed). It has no "Ready" label, on screen or for TalkBack | [live](captures/live.png), right | Critical | S | A labelled "Ready" control in a visible colour |
| 4 | Ready-check sheet | Does not name the singer, and lacks the most likely answer: "they are here, start". That is what makes the 4-tap path | [sheets](captures/sheets.png), middle | Critical | S–M, needs a spec change | "Start Elisa now" as the main button, then "Move to 3rd", then "Cancel" |
| 5 | Add singer, second use | After picking a singer, the next opening accepts one letter and locks (BUG-116). With finding 2, the host cannot see why | [keyboard-over-sheets](captures/keyboard-over-sheets.png), right: "Bru" typed, only "B" entered | Critical | S | Fix BUG-116 |
| 6 | Row swiped open | The singer's name slides away, so the host picks Absent or Remove without seeing for whom. On row 4 the "Later" heading goes too | [swipe-and-menu](captures/swipe-and-menu.png) | Major | M | Keep the name visible, or use a row menu titled with the name |
| 7 | Swipe actions | Remove looks like the others: its text colour differs from Absent by 1.01:1. The actions touch each other, and nothing on the row hints that it can be swiped | [swipe-and-menu](captures/swipe-and-menu.png) | Major | S | Error colour on Remove, gaps, and a visible row menu |
| 8 | Rows from 4 on | The song is hidden even when one is chosen (Joel Pinto's song appeared only when he reached row 3). The host cannot prepare tracks | [live](captures/live.png), compare both | Major | S | Show the song in every row |
| 9 | Long names and songs | Rows do not grow: text is cut in half (row 1) or runs into the next row (row 2) | [live](captures/live.png) | Major | S | One line each with "…", or let the row grow |
| 10 | Live, someone singing | Two filled Finish buttons do the same thing. After one tap the next singer is on stage and the button still says Finish, so a double tap could finish them as well (not tested) | [live](captures/live.png) | Major | S | Keep only the bottom button; ignore taps for a moment after Finish |
| 11 | Live, visual order | The eye goes to the purple block, not to the person on stage. Statistics come first, and Now Singing has neither heading nor container | [live](captures/live.png) | Major | M (Q3) | Now Singing first and strongest; statistics in one quiet line |
| 12 | Choose a song, opened | An empty sheet: no songs until you type, and no singer's name. "No song" and Cancel are cut off at the bottom edge | [sheets](captures/sheets.png), left | Major | M | List songs at once, title "Song for Hugo", buttons fully visible |
| 13 | Events list | The running event looks like any other and is listed below future ones. The venue is missing | [list-and-form](captures/list-and-form.png), left | Major | S–M | Running event on top with a LIVE mark; show the venue |
| 14 | Events list, text | "MechanicalK…": an internal name, cut off; "Bandoke" lacks its accent | [list-and-form](captures/list-and-form.png), left | Major | S | "Karaoke" / "Bandokê" |
| 15 | New Event, Mode | "Mechanical .." is cut off although there is free space beside it | [list-and-form](captures/list-and-form.png), right | Major | S | Full-width control |
| 16 | Paused | Only a small word says so. The main button is a greyed "Finish", and Resume is hidden in the menu | [paused-and-finished](captures/paused-and-finished.png), left | Major | S–M, needs a spec change | Main button becomes "Resume" |
| 17 | Main button | Always a play icon, also for Finish. MD3: "An extended FAB's icon should intuitively represent its action" | [live](captures/live.png) | Major | S | One icon per label; together with Q1's `SfButton` |
| 18 | Finished | Still shows "Nobody on stage", "Up Next", a Ready box and a greyed "Next singer" | [paused-and-finished](captures/paused-and-finished.png), right | Minor | M | A summary: sung, absent, duration |
| 19 | Dates | Portuguese dates in an English app, in two formats ("sex. 1 jan." and "sex., jan. 1 2027") | [list-and-form](captures/list-and-form.png) | Minor | S | One English format |
| 20 | New Event | Save appears twice, top and bottom | [list-and-form](captures/list-and-form.png), right | Minor | S | Keep one |
| 21 | Status bar | Default .NET purple (#512BD4) on every screen. Cropped from the captures, because it showed private notifications | Seen; measured | Minor | S | Surface colour |
| 22 | Performance screen | Repeats the live card with larger buttons; more than a third is empty, and "No video" leads nowhere | [performance](captures/performance.png) | Minor | M (Q3) | Give it a purpose (lyrics, large timer) or drop it |
| 23 | Alignment | Row numbers sit below the names; "Later" and the sheet titles are indented differently from their neighbours; Cancel sits above the field | [live](captures/live.png), [sheets](captures/sheets.png) | Minor | S | One left edge, centred numbers |
| 24 | Statistics | "ETA --" where REQ-QUEUE-22a asks for "--:--"; "ETA" does not say of what | [paused-and-finished](captures/paused-and-finished.png), right | Minor | S | "Ends about 20:46" |
| 25 | End event | The irreversible button looks neutral | [sheets](captures/sheets.png), right | Minor | S | Error colour |
| 26 | Top menu button | 40×48 dp, under our 48 dp minimum (already known, T-064) | Measured | Minor | S, governed | With the app bar task |
| 27 | Bottom bar | MD3: the bottom app bar "is no longer recommended and should be replaced with the **docked toolbar**" | [live](captures/live.png) | Minor | Q3 | Decide in Q3 |

## The starting points of this item, checked

| Starting point | Result |
|---|---|
| Statistics above Now Singing | Confirmed (11) |
| "Later" rows show no song | Confirmed (8) |
| Remove looks like the other actions | Confirmed (7) |
| Next rows clip their content | Confirmed with long text (9); short text fits |
| Main button always shows play | Confirmed (17) |
| Bottom app bar not recommended | Confirmed (27) |
| Purple status bar | Confirmed (21) |
| Row numbers not aligned | Confirmed (23) |
| Add singer: no focus, Cancel above the field, half empty | Confirmed (2, 23) |
| Light keyboard in a dark app | **Not on this phone:** the keyboard was dark |

## Contrast

| Element | Ratio | Needed | Result |
|---|---:|---:|---|
| Ready box, unticked, on purple (measured) | 1.04 | 3 | **Fail** |
| Ready box, ticked, fill on purple (measured) | 1.39 | 3 | Fail for the box; the white tick is visible |
| Names and songs on purple | 4.54 | 4.5 | Just passes; weak in a dim room |
| Secondary text on the background | 10.9 | 4.5 | Pass |
| Main button text | 7.7 | 4.5 | Pass |

## Wording

| Now | Suggested |
|---|---|
| Next singer is not Ready | Is Elisa ready? |
| Move to end of Next 3 | Move to 3rd |
| ETA 20:46 | Ends about 20:46 |
| MechanicalKaraoke | Karaoke |
| Add Anaxo | Add "Anaxo" as a new singer |
| Nobody on stage (Finished) | Event finished |

## What works well: keep it

- One tap to finish and promote when the next singer is Ready.
- The main button is large, in thumb reach, and its text says what happens next.
- The timer is big and easy to read.
- Undo is always in the same place.
- "Already in the queue" appears next to the thumb and reads clearly ([capture](captures/feedback-line.png)).
- The End event text states the consequence plainly.
- Main controls measured 48 dp or more, except the top menu button.

## The three changes to do first

1. **Make the sheets safe:** Back closes them, the keyboard never hides the field or the results, and BUG-116 is fixed (1, 2, 5).
2. **Fix the Ready step:** a visible, labelled Ready control and "Start now" in the Ready-check (3, 4).
3. **Show who and what in every row:** the song in all rows, text that fits, and the name in view while choosing an action (6, 8, 9).

The first two are worth doing before the Q3 redesign, because they affect every event and any design needs them.

## Limits

- **Assumed, not seen:** the double-tap risk in 10; how the app feels in a dim, loud room (judged from contrast and tap counts only).
- **Not checked:** TalkBack order and speech (only its labels were read), larger font sizes, loading and error states, empty events list, drag to reorder, the performance screen with a video, landscape, iOS.
- **Back** was tried in two sheets. The others share the same code, so the same result is likely.
- The event times in the captures are off by three hours because of how the test data was created. That is not an app fault.
- **Coming from the `guidelines-live-sources` work** (not in this build): Save moves to the top app bar of all forms (20), and the window resizes for the keyboard (BUG-105), which may help with 2. Check both again after the merge.
- Sources: MD3 through Context7, from m3.material.io/components/extended-fab/guidelines and /components/toolbars/overview. Syncfusion options: see Q1 (`component-comparison.md`).

## Recheck after the merge (2027-01-02, builds 0.3.0-alpha.0.364 and .371)

- **Finding 2: mostly solved.** Both sheets rise with the keyboard; the typed text, the suggestions and the song results stay visible. Still open: in Add singer the open suggestion menu covers the sheet's title and Cancel.
- **Finding 20: solved.** New Event has one Save, in the top bar.
- **Finding 12: still there.** "No song" is cut off at the bottom edge when Choose a song opens.
- **New:** after picking a song the keyboard stays open over the queue; the Queue row shows the raw text "MechanicalKaraoke"; the search box in Choose a song is a plain underline, unlike the other fields.
