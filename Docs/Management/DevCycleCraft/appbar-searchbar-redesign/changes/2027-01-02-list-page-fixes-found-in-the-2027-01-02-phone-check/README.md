---
id: list-page-fixes-found-in-the-2027-01-02-phone-check
title: List page fixes found in the 2027-01-02 phone check
status: 💡 Pending
target: 2027-01-02
parent: appbar-searchbar-redesign
goal: Filter chips line up with the search bar and all lists show the same selection title.
kind: change
---

# List page fixes found in the 2027-01-02 phone check

Source: phone check on the S23, builds 0.3.0-alpha.0.364 and .371, screen reader off (`Docs/DevEnv/device-debug-log.md`). Nothing is fixed yet.

## Problems

1. Artists: the filter chips start at 18dp, the search bar at 24dp (12dp when focused). The gap above the chips is large.
2. In selection mode Songs shows "Songs / 1 selected"; the other lists show "1 selected".
3. Queue list: the search bar sits lower than on the other lists, and a selected row loses its subtitle, status and menu.

**Coordinate with** `split-crudlistviewmodelbase-into-smaller-focused-types`, which changes the same shared list code.
