---
id: version-name-never-goes-below-an-earlier-build
title: Version name never goes below an earlier build
status: 💡 Pending
target: 2026-12-02
parent: app-versioning
goal: A build never shows a lower version name than an earlier build of the same line, so testers can tell which build is newer
kind: change
---

# Version name never goes below an earlier build

A build never shows a lower version name than an earlier build of the same line, so testers can tell which build is newer


## Problem
On 2026-12-01 the phone had `0.3.0-alpha.0.79` (versionCode 3021) installed over `0.3.0-alpha.0.236` (versionCode 3013) from 2026-11-28. The **versionCode went up**, so Android accepted the update correctly (REQ-BID-05, amended 2026-11-27). Only the **version name** shown in the app went down: MinVer computes it from the latest tag plus the "height", and the height depends on which line of commits is followed after a merge. Helder flagged that a lower version shown after a higher one is critical in production.

## Open for Helder (spec not written)
- Whether the version name must be strictly monotonic like the versionCode, and how (for example a height that counts all commits, or a build guard that refuses a lower name).
- Whether release builds need a guard against a lower versionCode than the last released one.

Context: `MyVocaList/MyVocaList.csproj` (MinVer settings and the `SetVersionFromMinVer` target), parent spec `app-versioning`.
