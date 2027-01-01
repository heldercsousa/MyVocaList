---
id: split-crudlistviewmodelbase-into-smaller-focused-types
title: Split the shared CRUD list code (CrudListViewModelBase and CrudListView) into smaller focused types
status: 🟡 In Progress
target: 2027-01-01
section: DevCycleCraft
parent: crud-list-deduplication
goal: Make the shared CRUD list code easier to read, test and change, with no change in what the user sees.
gate: Helder approves the design before any code change.
kind: change
---

# Split the shared CRUD list code (CrudListViewModelBase and CrudListView) into smaller focused types

Make the shared CRUD list code easier to read, test and change, with no change in what the user sees.

## Problem

`MyVocaList/UI/ViewModels/CrudListViewModelBase.cs` has 598 lines (2027-01-01) and does five jobs in one class:

1. Paged loading, with stale-load protection and the shimmer
2. Search delay and cancellation
3. Selection (the same "clear selection" block is written 4 times)
4. Delete confirmation
5. Item menu and item actions sheet

The visual side has the same problem: `MyVocaList/UI/Components/CrudListView` has 487 lines of code-behind and
260 of XAML. Helder added it to this item on 2027-01-01.

The ViewModel also holds `PHASE2-INSTRUMENTATION` timing code marked for removal once `page-load-frozen` closes. That item is Done.

## Mandatory support

Before the design:

- Invoke the `modern-csharp-coding-standards` skill, including its composition and anti-pattern files.
- Consult the Microsoft Learn MCP for C# and .NET guidance.
- Use Context7 for CommunityToolkit.Mvvm when observable properties or commands move to another class.

The design names the guidance behind each choice. Project rules win where the skill differs (nullable types, Result type).
If a source is unavailable, tell Helder and use the next one in `workflow.md` Rule 6.

## Direction to evaluate (not a decision)

Composition: small classes for loading, selection and item actions, with a thin base that connects them.
Splitting the class into `partial` files alone does not count: it moves lines without reducing what the class does.

## Constraints

- Same behaviour for the user.
- The `ICrudListViewModel` contract and the XAML bindings keep working.
- The stale-result protection (BUG-089) and the shimmer rules (REQ-DLH-01, REQ-DLH-05) stay.
- Existing tests are not modified: `CrudListViewModelBaseTests`, `CrudListStaleLoadTests`, `LoadingHoldTests`, `LoadingHoldShimmerTests`.

## Before any code change

Consumer map, risk per consumer and Helder's approval. Starting list, to be confirmed by a fresh search:
`VenuesViewModel`, `PersonsViewModel`, `ArtistsViewModel`, `SongsViewModel`, `QueueViewModel`.
`SongFormViewModel` and `PersonFormViewModel` also mention the type.

## Two tracked parts

`CrudListView` is a governed component, so each part has its own task, consumer map, risk table, task-log entry and commits:

1. **ViewModel:** `CrudListViewModelBase`
2. **View:** `CrudListView`, after part 1 is merged, with an MD3 review showing that nothing visible changes

All code edits happen in a worktree on a task branch.

## Done when

- Each type has one job.
- All tests and the Android build pass.
- The list pages are checked on a device: load, search, load more, refresh, select, delete, item menu.
