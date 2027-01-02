---
id: BUG-117
title: Queue actions sheet can offer Edit and Delete for the wrong event state
status: 💡 Pending
severity: Major
target: 2027-01-02
section: DevCycleCraft
parent: crud-list-deduplication
goal: The actions sheet opened by a long press enables Edit and Delete for the event it was opened on, as the row menu does.
kind: bug
---

# Queue actions sheet can offer Edit and Delete for the wrong event state

The actions sheet opened by a long press enables Edit and Delete for the event it was opened on, as the row menu does.

## Details

- **Seen on:** found by reading the code (2027-01-02), not reproduced on a device.
- **Where:** Queue list. It is the only list that limits Edit and Delete by the item's state.
- **Steps:** select a row, then long-press another row whose event cannot be edited or deleted. The actions sheet opens.
- **Result:** Edit and Delete keep the state they had before the sheet opened, so they can be enabled for a started event or disabled for a new one.
- **Cause:** `CrudListItemActions.OpenSheet` sets the item without telling the two commands to check again. `OpenMenu` does tell them.
- **Limits the damage:** the service still refuses to delete an event that cannot be deleted.
- **Older than** the split of the shared list code (same behaviour before it).
- **Severity is a proposal.**
- **Fix needs** a regression test that fails first (`bug-tracking.md`).
