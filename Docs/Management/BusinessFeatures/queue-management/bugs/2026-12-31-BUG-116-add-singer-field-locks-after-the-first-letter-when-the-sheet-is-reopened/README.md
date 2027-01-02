---
id: BUG-116
title: Add singer field locks after the first letter when the sheet is reopened
status: ✅ Done
severity: Major
target: 2026-12-31
section: BusinessFeatures
parent: queue-management
goal: The Add singer sheet always reopens ready for typing. Today, after one singer was picked, the next opening locks the field after one letter until X is tapped.
closed: 2027-01
kind: bug
---

# Add singer field locks after the first letter when the sheet is reopened

The Add singer sheet always reopens ready for typing. Today, after one singer was picked, the next opening locks the field after one letter until X is tapped.

## Details

- **Seen on:** Add singer sheet of the live queue, emulator, build with F2 (2026-12-31).
- **Steps:** add a singer by picking a name, open the sheet again, type one letter.
- **Result:** the field locks. Tapping X unlocks it.
- **Confirmed on the phone** (S23, build 0.3.0-alpha.0.357, 2027-01-01, by the queue review session). It did not happen when the sheet had been closed with Cancel.
- **Cause (from reading the code):** the pick sets `IsLocked`, and the sheet resets only the text when it reopens.
- **Possible fix:** `IsPickLockEnabled="False"` on this field, an existing option (REQ-ACF-29), because a pick closes the sheet anyway.
- **Not known:** whether this happened before F2. The severity is a proposal.
