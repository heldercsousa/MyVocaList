# Requirements: split the shared CRUD list code

## User stories

- As the developer, I want each job of the shared list code in its own type, so that I can read, test and change one job
  without reading the others.
- As the karaoke admin, I want the five lists to behave as they do today, so that the change costs me nothing.

## Acceptance criteria

### Structure

- **REQ-CLSP-01:** The system SHALL implement each of these jobs in its own type: paged loading, search delay, selection,
  delete confirmation, item actions, list selection mirroring, loading skeleton.
- **REQ-CLSP-02:** `CrudListViewModelBase` SHALL contain no cancellation source, load generation counter, page counter or
  pending confirm action.
- **REQ-CLSP-03:** The change SHALL NOT split either type into `partial` files as a way to reduce its size.

### Unchanged contract

- **REQ-CLSP-04:** The public and protected members of `CrudListViewModelBase` SHALL stay the same, except for the removed
  `OnAfterLoad`. `ICrudListViewModel` and the bindable properties of `CrudListView` SHALL stay the same.
- **REQ-CLSP-05:** The five derived ViewModels, their pages and the existing tests SHALL need no edit.
  `CrudListPageBase` changes only under REQ-CLSP-12.

### Unchanged behaviour

- **REQ-CLSP-06:** WHEN a newer first-page load starts, THEN rows from an older first-page load or load-more SHALL NOT be
  applied (BUG-089).
- **REQ-CLSP-07:** WHEN a first load, later visit, search or filter reload runs, THEN the skeleton SHALL show until the
  newest such load applies its rows, is cancelled or fails (REQ-DLH-05). Pull-to-refresh and load-more SHALL NOT show it.
- **REQ-CLSP-08:** WHEN the search text changes again inside the delay, THEN only the last text SHALL be fetched, and every
  cancellation source SHALL be disposed.
- **REQ-CLSP-09:** WHEN the user selects rows, selects all, clears or presses back, THEN the list and the ViewModel SHALL
  hold the same selection and count as before the change.
- **REQ-CLSP-10:** WHEN the same steps run on the builds before and after the change, THEN the five lists SHALL show the same
  layout, colours, text and sheet coverage in each of these states: loading, rows, empty, no results, selection, confirm sheet,
  item actions sheet, item menu. States that a list cannot reach are skipped and named in the task log.

### Safety and clean-up

- **REQ-CLSP-11:** IF a binding in `CrudListView` or its new child components names a member that does not exist, THEN a unit
  test SHALL fail and name the file and the member. Those files SHALL produce no XC0022, XC0023, XC0024 or XC0025 warning.
- **REQ-CLSP-12:** The `PHASE2-INSTRUMENTATION` code SHALL be removed from `CrudListViewModelBase` and `CrudListPageBase`.

## Validation rules

None. No user input rule changes.

## Out of scope

- Any visible or behavioural change, including known issues of the lists.
- Replacing the skeleton with `SfShimmer`, or changing `FloatingToolbar` (queue item Q1 covers both).
- Exposing the new types to XAML (approach B).
- The derived ViewModels and other large ViewModels, such as `SongFormViewModel`.

## Domain vocabulary

- **Shared list code:** `CrudListViewModelBase` and `CrudListView`.
- **Collaborator:** an internal class that does one job for the shared list code.
- **Host:** the type that owns a collaborator and holds the state that screens bind to.
- **First-page load:** a load that replaces the rows. **Load-more:** a load that appends a page.
- **Skeleton:** the grey placeholder rows shown while a first-page load runs.
