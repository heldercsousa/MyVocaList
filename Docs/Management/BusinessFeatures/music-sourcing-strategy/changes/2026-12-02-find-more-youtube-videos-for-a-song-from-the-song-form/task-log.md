# Task log — "Find videos" page

---
## Task: T2 — address evaluation service, search text with missing parts
**Plan:** `plan.md`
**Status:** To Review
**Started:** 2026-12-10
**Completed:** 2026-12-10

### Changed files:
- `Domain/ServicesInterfaces/IYouTubeAddressService.cs`
- `Services/YouTubeAddressService.cs`
- `Domain/Rules/YouTubeSearchLinkRules.cs`
- `MyVocaList/Extensions/ServiceCollectionExtensions.cs` (DI registration, called from `MauiProgram.cs`)
- `Tests/Unit/Services/YouTubeAddressServiceTests.cs`
- `Tests/Unit/Domain/YouTubeSearchLinkRulesTests.cs`
- `design.md`, `task-log.md`, `MyVocaList.sln`

### AC traceability
| AC ID | Criterion | Implementation | Tests |
|-------|-----------|----------------|-------|
| REQ-YTS-01 | Title and/or artist plus `karaoke`; `karaoke` alone | `YouTubeSearchLinkRules.BuildResultsUrl` | `BuildResultsUrl_MissingParts_UsesOnlyWhatIsSet` |
| REQ-YTS-04 | A linked or pending video shows "Added" (logic only; the bar is T3) | `YouTubeAddressService.Evaluate` | `YouTubeAddressServiceTests` (all five) |

The form button and page opening of REQ-YTS-01 are T4.

### Build notes
Red seen first: 13 failing. Tests: 2273 passed, 0 failed. Android build: 0 errors. No UI change, so no emulator check.
