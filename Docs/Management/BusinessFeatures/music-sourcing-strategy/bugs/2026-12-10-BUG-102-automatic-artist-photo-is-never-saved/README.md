---
id: BUG-102
title: Automatic artist photo is never saved
status: ✅ Fixed
severity: Major
target: 2026-12-10
parent: music-sourcing-strategy
goal: ArtistProfileService.AdoptPhotoIfMissingAsync passes a bare bool to UnitOfWork.ExecuteAsync, which has no success signal and throws, so the adopted photo is rolled back; found by code reading in plan review, not yet reproduced
closed: 2026-12
kind: bug
---

# Automatic artist photo is never saved

ArtistProfileService.AdoptPhotoIfMissingAsync passes a bare bool to UnitOfWork.ExecuteAsync, which has no success signal and throws, so the adopted photo is rolled back; found by code reading in plan review, not yet reproduced


## Resolution (2026-12-10)

Fixed in f8ae8b5c. The regression test `Tests/Integration/UnitOfWork/Bug102RegressionTests.cs` (real UnitOfWork, real SQLite) failed first with `InvalidOperationException: Boolean carries no success signal`, which confirms the cause found by code reading, then passed. Not yet checked on a device.
