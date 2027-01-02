# Tasks: test suite reduction

Markers: `[ ]` available, `[~]` claimed, `[x]` committed.

- [x] **T0** Register the item, move the removal list here, register two follow-ups.
- [x] **T1** Change the rules (`amend:` commit). Helder reviews the text. Depends on T0.
- [~] **T2** Baseline: full suite, branch coverage, Stryker.NET trial on one service file. Fix the Stryker guide. Depends on T0.
- [x] **T3a** [P] Cut area A, except the four files in T3e. Depends on T1, T2.
- [x] **T3b** [P] Cut area B. Depends on T1, T2.
- [x] **T3c** [P] Cut area C. Depends on T1, T2.
- [~] **T3d** [P] Cut area D. Depends on T1, T2.
- [ ] **T3e** Cut `CrudListViewModelBaseTests`, `CrudListStaleLoadTests`, `LoadingHoldShimmerTests` and `LoadingHoldTests`. They are the safety net of the CRUD list split (`task/crud-list-split`): do not change them until its part 1 is on `develop`. Depends on T3a.
- [ ] **T4** Prove nothing important was lost: full suite, comparison with the baseline, five bug regressions broken on purpose. Depends on T3a to T3e.
- [ ] **T5** Final report and merge to `develop` after Helder's review. Depends on T4.

## Rules for T3

- Order per file: merge, move unique checks into the survivor, delete, build, run the area's tests, commit.
- Edit files under `Tests/` only.
- If a listed test has changed since 2027-01-01, or its survivor does not prove the same thing, keep it and record it in `task-log.md`.
- Survivors shared between areas are listed in `task-log.md` before the wave starts. An agent never deletes a test outside its own area.
