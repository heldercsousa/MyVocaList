---
id: BUG-119
title: Back leaves the live queue instead of closing the open sheet
status: ✅ Done
severity: Major
target: 2027-01-02
section: BusinessFeatures
parent: queue-management
goal: Back closes the sheet that is open on the live queue and stays on the live queue. Today Back leaves the live event while the sheet is still open.
closed: 2027-01
kind: bug
---

# Back leaves the live queue instead of closing the open sheet

Back closes the sheet that is open on the live queue and stays on the live queue. Today Back leaves the live event while the sheet is still open.

## Details

- **Seen on:** S23, debug 0.3.0-alpha.0.371, over the USB cable, 2027-01-02. Finding 1 of the Q2 review (`ux-review.md`).
- **Steps:** open the live queue, open Add singer, press Back. With the keyboard open, the first Back hides the keyboard and the second one shows the bug.
- **Result:** the app goes to the Queue list and the sheet stays open.
- **Cause:** `QueueLivePage` does not handle Back, so Shell leaves the page. This also breaks REQ-QUEUE-30a for the Ready-check sheet.
- **Fix:** Back closes the open sheet first (REQ-QUEUE-17d, added with this bug).
