---
id: tests-for-risky-behaviour-that-has-none
title: Tests for risky behaviour that has none
status: 💡 Pending
target: 2027-01-01
section: DevCycleCraft
parent: test-suite-reduction
goal: Cover what can lose a user's data or block them, starting with restoring a backup and upgrading with two identical singers.
gate: Starts after the reduction is merged.
kind: change
---

# Tests for risky behaviour that has none

Cover what can lose a user's data or block them, starting with restoring a backup and upgrading with two identical singers.


## Gaps found by the audit, most serious first

1. `BackupService.RestoreFromBundleAsync` overwrites the live database and has no test. A successful export and the 10-snapshot limit are untested too.
2. Upgrading with two identical singers without email or valid birthday: `PersonIdentityUniqueIndex` may abort the migration. The BUG-090 test uses different names.
3. Text typed in the song form while a shared link is still filling it.
4. `DeleteVenuesAsync` when some venues can be deleted and others cannot.
5. `EventService.UpdateAsync`: the duplicate check must leave out the event itself.
6. Singer form: "email already registered" is placed by searching the message for "Email".
7. Queue: no test notices when remove, mark absent or promote forgets to save. The unit tests change the objects in memory, so prove it on the real database.
8. Failed deletes in the songs, artists and singers lists.

Confirm each gap against the code before writing its test.
