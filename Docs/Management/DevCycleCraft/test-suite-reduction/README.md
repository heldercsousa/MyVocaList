---
id: test-suite-reduction
title: **Test suite reduction**
status: ✅ Done
target: 2027-01-01
section: DevCycleCraft
goal: Cut the oversized test suite by about half, keeping every test that catches a real bug. Change the rules that made it grow so it does not grow back.
pointer: DevCycleCraft/test-suite-reduction/
closed: 2027-01
order: 177
kind: feature
---

# Test suite reduction

Plan approved by Helder on 2027-01-01. Steps: `tasks.md`. Tests to remove or merge: `removal-list.md`. Results: `task-log.md`.

## Why

2,358 test methods in 45.5k lines, for about 28k lines of app code and 19 pages. Between 8 and 17 November 2026 the count went from 704 to 1,463.

| Area | Now | Delete | Merge away | Keep |
|---|---|---|---|---|
| A. Song/list view models, unit of work | 471 | 169 | 58 | 244 |
| B. Other view models, components, domain, architecture | 642 | 193 | 172 | 277 |
| C. Song and artist services | 521 | 231 | 54 | 236 |
| D. Other services, repositories, migrations | 724 | 226 | 191 | 307 |
| **Total** | **2,358** | **819** | **475** | **1,064** |

## Causes

1. Our rules asked for one acceptance criterion per test, all branches and a test per `if`. No rule said merge or delete.
2. The same rule is proven in the domain, the service, the real database and the view model.
3. Every feature or bug adds a new test file with copied setup.
4. Mock-call checks pin how the code works, not what the user gets.
5. Constants, records, registrations, removed providers and uncalled methods are tested.
6. Restoring a backup overwrites the live database and has no test.

## Decisions

- **Rules change first**, otherwise the tests grow back.
- **Before deleting a duplicate, move any check only it makes into the surviving test.**
- **A bug the suite caught before and misses after the cut means a test is restored.** Stryker.NET (`--disable-bail`) checks this where it works; branch coverage elsewhere.
- **19 tests on hold stay for now.** 14 wait for Helder's decision on songs picked online; 5 cover an artist picture fill that no longer happens.
- **`NextSingerAlertService` stays**, its tests go. Write tests when it is connected to a page.
- **No production code changes here.** Uncalled code and missing tests are separate items.

## Out of scope, registered separately

- Missing tests for risky behaviour.
- Production code nobody calls.
