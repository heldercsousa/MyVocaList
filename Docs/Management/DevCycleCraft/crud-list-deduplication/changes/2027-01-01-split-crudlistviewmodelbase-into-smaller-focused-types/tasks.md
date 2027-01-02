# Tasks: split the shared CRUD list code

Steps, files and tests per task: [plan.md](plan.md). All tasks are sequential: each edits a file the previous one changed.
Design approved by Helder on 2027-01-01.

## Part 1: ViewModel

- [x] **1. Gap tests, then dead code** [SEQUENTIAL] · Risk: Low · Demo: six gaps covered; build passes without the timing code
- [x] **2. `SearchDebouncer`** [SEQUENTIAL] · Risk: Medium, cancellation · Demo: typing still runs one search
- [x] **3. `CrudListSelection`** [SEQUENTIAL] · Risk: Medium, order of changes · Demo: selection tests pass unmodified
- [x] **4. `CrudListDeleteConfirmation`** [SEQUENTIAL] · Risk: Medium, deletes data · Demo: one confirm, one delete
- [x] **5. `CrudListItemActions`** [SEQUENTIAL] · Risk: Medium, command refresh · Demo: menu and sheet tests pass unmodified
- [x] **6. `CrudListLoader`** [SEQUENTIAL] · Risk: High, concurrent loads (BUG-089) · Demo: stale-load tests pass unmodified
- [x] **7. Close part 1** [SEQUENTIAL] · Risk: Medium · Demo: the five lists work on the emulator; merged to `develop`

## Part 2: View (governed component)

Waits for task 7 and for the `SearchBar` and `FloatingToolbar` changes of 2027-01-01 on `develop`.

- [x] **8. Binding check** [SEQUENTIAL] · Risk: Low · Demo: a wrong binding name fails a test
- [x] **9. `ListSelectionMirror`** [SEQUENTIAL] · Risk: High, two-way sync · Demo: mirror tests pass
- [x] **10. `CrudListSkeleton`** [SEQUENTIAL] · Risk: Medium, visible · Demo: same loading placeholder
- [x] **11. Sheet panels** [SEQUENTIAL] · Risk: Medium, visible · Demo: same sheets, still covering the search bar
- [~] **12. Close part 2** [SEQUENTIAL] · Risk: Medium · Demo: screens before and after match; merged to `develop`

**MD3 review, consumer map, risk per consumer and approval** for part 2: [design.md § Consumer map and risk](design.md).
