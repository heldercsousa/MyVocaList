# Task log — Remove DevExpress leftovers and slim the guidelines

## 2026-12-11 — Plan sections A to D (To Review)

### Changed files

- Guides and tooling: commits `c6ab18f1` (DevExpress guidance removed) and `4df7f048` (stale samples and duplicates replaced with pointers; `plansDirectory` is now `.claude/plans`).
- Code: commit `08150359`, merged by `8c4e89ee`. `AutocompleteDXFieldLogic` and its tests renamed to `AutocompleteFieldLogic`; DevExpress mentions removed from comments in `AutocompleteField`, `CrudListView`, `ListItemLeadingMonogram`, `Menu`, `FloatingToolbar`, `SongFormPage.xaml`, `VenueMapPickerPage.xaml` and `AutocompleteFilterSfTests`.
- `CLAUDE.md` and `.claude/rules/constraints-registry.md`: approved by Helder, commit `21f1cfe1`.

### Consumer map and risk (component-change governance)

| Component | Consumers | Risk and check |
|---|---|---|
| `AutocompleteField` | `ArtistFormPage`, `PersonFormPage`, `SongFormPage` | Logic class renamed, public API unchanged: build and tests |
| `CrudListView` | `ArtistsPage`, `PeoplePage`, `SongsPage`, `VenuesPage` | Comments only: build |
| `Menu` | `CrudListView` | Comment only: build |
| `FloatingToolbar` | `CrudListView` | Comment only: build |
| `ListItemLeadingMonogram` | `PeoplePage` | Comment only: build |

### Verification evidence

- Android build on merged `develop`: exit 0.
- `dotnet test` on merged `develop`: 2470 passed, 0 failed, 0 skipped.
- Hook and script tests: 122 passed. `claude plugin validate .claude/skills`: passed.
- No emulator run: no behaviour or markup change.

### Deviations and follow-ups

- `md3-autocomplete-mobile-ux-guideline.md` stays in place: it already carries an ABANDONED banner and shipped history links to it.
- `FloatingToolbar` is missing from the governed list in `component-safety-gate.md`, although four pages use it through `CrudListView`.
- Plan section E (agent and guidance loading) approved 2026-12-11.

## 2026-12-11 — Plan section E (To Review)

### Changed files
- `.claude/agents/implementor.md` (`autoCompactWindow: 150000`, redundant read lines removed, stale SDD path fixed); `verifier.md`, `spec-reviewer.md`, `plan-reviewer.md` (`effort: medium`).
- `.claude/rules/path-tests.md`, `path-ui.md`, `path-viewmodels.md`, `path-infra.md`: commit `9a6a4ef1`.

### Verification evidence
- One-rule trial passed: an implementor read a test file inside a worktree and received the `path-tests.md` text after the read, not before. Only that rule was tried.

### Follow-ups
- `context: fork` on `/sln-review`: not tried; try it on the next real review.

## 2026-12-11 — Plan section F (To Review)

Go-ahead: Helder's goal "complete the changes to guidelines", set after both pending items were put to them.

### Changed files
- `CLAUDE.md` (SDD priority line) and `.claude/library/spec-writing-guide.md`: commit `d9d085b9`.

### Verification evidence
- All 18 section headings kept; guide went from 20,761 to 16,248 bytes.
- Documented-command guard: 15 tests OK.
