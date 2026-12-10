---
id: BUG-102
title: Automatic artist photo is never saved
status: 💡 Pending
severity: Major
target: 2026-12-10
parent: music-sourcing-strategy
goal: ArtistProfileService.AdoptPhotoIfMissingAsync passes a bare bool to UnitOfWork.ExecuteAsync, which has no success signal and throws, so the adopted photo is rolled back; found by code reading in plan review, not yet reproduced
kind: bug
---

# Automatic artist photo is never saved

ArtistProfileService.AdoptPhotoIfMissingAsync passes a bare bool to UnitOfWork.ExecuteAsync, which has no success signal and throws, so the adopted photo is rolled back; found by code reading in plan review, not yet reproduced

