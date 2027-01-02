---
id: BUG-118
title: Pull-to-refresh spinner stays on when the refresh fails
status: 💡 Pending
severity: Major
target: 2027-01-02
section: DevCycleCraft
parent: crud-list-deduplication
goal: A failed list refresh ends the spinner, keeps the rows on screen and lets the user pull again.
kind: bug
---

# Pull-to-refresh spinner stays on when the refresh fails

A failed list refresh ends the spinner, keeps the rows on screen and lets the user pull again.

## Details

- **Seen on:** found by reading the code (2027-01-02), not reproduced on a device.
- **Where:** all five lists. Some deletes and saves also run this refresh.
- **Steps:** pull to refresh while the data read fails.
- **Result:** the spinner stays on.
- **Cause:** `CrudListViewModelBase.RefreshAsync` turns `IsRefreshing` off after the load, not in a `finally`, so an error skips it.
- **Not known:** what else happens to the error. The refresh command does not catch it, so it is thrown again on the UI thread; check on a device whether the app closes. If it does, the severity is Critical.
- **Older than** the split of the shared list code (same behaviour before it).
- **Severity is a proposal.**
- **Fix needs** a regression test that fails first (`bug-tracking.md`).
