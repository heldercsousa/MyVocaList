---
id: g5-c-data-tests-and-crud-guides-point-to-living-examples
title: G5 C#, data, tests and CRUD guides point to living examples
status: ✅ Done
target: 2026-12-30
section: DevCycleCraft
parent: guidelines-live-sources
goal: Replace copied code and generic advice with links to real files in the solution.
gate: waits for G6
closed: 2026-12
kind: change
---

# G5 C#, data, tests and CRUD guides point to living examples

Rule, source table and findings: `Docs/Management/DevCycleCraft/guidelines-live-sources/README.md`.

**Owns:** `.claude/library/`: `code-style-reference.md`, `database-*.md`, `testing-*.md`, `crud-*.md`, `syncfusion-patterns.md`, `dialogs-validation.md`
**After:** G6

## Scope

Label every section of the owned files *keep*, *living example*, *source link* or *delete*, apply it, and record the
table here for Helder to review. Keep the `##` headings that other files link to, or fix those links.
Never delete a project decision, a known trap or a Helder ruling.
- Remove the retired search commands from `crud-checklists.md`.

## Done when

Every linked example exists.

## Result (2026-12-30): sections that were not simply kept

| File § Section | Label | Why |
|---|---|---|
| code-style § XML docs, async, ViewModel, returns, exceptions | living example | Real services and base classes |
| code-style § Design principles, modern C# | delete | Common knowledge |
| code-style § DI | keep, corrected | Two names no longer exist; singleton services were missing |
| database-setup § Tests guarantee schema | living example | `TestDbContextFactory.cs`; one claim was wrong |
| database-setup § Maintenance, sync, `-p Infra` | keep | Merged |
| crud-form § Layout, Save/Cancel | living example | `SongFormPage.xaml` |
| crud checklists | living example | Base class, `VenuesViewModel.cs`, `VenuesPage.xaml.cs`; retired search commands gone |
| crud supporting § Confirm, shimmer, empty state | living example | Real components; a false claim removed |
| crud app bar § Overflow button ban | keep, narrowed | Applies to selection mode only; browse mode uses the button (REQ-OVFM-09, -10) |
| testing § Samples per test type | living example | Real tests |
| testing § Anti-patterns, regression, "Builder must not modify" | delete | Already in `rules/testing.md` or the audit checklist |

Sizes in bytes: C#, data and forms 29,525 → about 20,200; CRUD list 20,425 → 11,926; testing 16,601 → about 5,300.

## Answered (Helder, 2027-01-01: "always follow MD3 recommended patterns")

1. **Confirm sheet height:** the code keeps 0.32. MD3 lists the height as "Variable", with an initial position of at most 50% of the screen.
2. **Save button:** Save moves to the top app bar on all forms. Item `all-full-screen-forms-save-from-the-top-app-bar`.
3. **Silent catches:** both now catch only the expected errors and log them.
