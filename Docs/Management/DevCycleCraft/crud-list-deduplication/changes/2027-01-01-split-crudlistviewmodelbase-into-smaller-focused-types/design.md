# Design: split the shared CRUD list code

Requirements: [requirements.md](requirements.md). Approach A chosen by Helder on 2027-01-01. Design approved by Helder on 2027-01-01.

## Approaches

| Approach | Trade-off | Result |
|---|---|---|
| **A. Internal collaborators behind the same public surface** | The base still declares and forwards what screens bind to | **Chosen** |
| B. Observable objects that screens bind to (`Selection.Count`) | Smallest base, but bindings and many tests are rewritten | Possible later |
| C. Chain of base classes | Shorter files, but every screen still inherits everything | Rejected |

**Guidance used**

- `modern-csharp-coding-standards`: composition over inheritance; no deep hierarchies. It also advises against abstract
  base classes. We keep one, because five ViewModels share its contract and removing it would mean approach B.
- Microsoft Learn, *Base Classes for Implementing Abstractions*: where a base class helps only its implementers, delegate to
  an internal implementation.
- Microsoft Learn, *Architectural principles*: single responsibility; collaborators state what they need.
- Microsoft Learn, *Compiled bindings* (MAUI 10): `x:DataType` on each scope, and on each binding with its own `Source`.
- `component-safety-gate.md`, authoring guidelines 1 and 4: a small interface owned by the component; pure logic tested.

## Architecture

UI layer only. No Domain, Infra, Service, database or DI change: the base creates its collaborators.

### Part 1: ViewModel (`MyVocaList/UI/ViewModels/CrudList/`)

| Type (all `internal sealed`) | Job | Takes from the base |
|---|---|---|
| `CrudListLoader<TItem>` | First page, load-more, refresh; page, query and both generation counters | `_currentPage`, `_currentSearchQuery`, `_loadGeneration`, `_queryGeneration`, `_isLoading` |
| `SearchDebouncer` | Delay, cancel, dispose | `_searchCts` |
| `CrudListSelection<TItem>` | Begin, toggle, toggle all, clear | The clear block written 4 times today |
| `CrudListDeleteConfirmation<TItem>` | Request, confirm once, dismiss | `_pendingConfirmAction` |
| `CrudListItemActions<TItem>` | Target item; open, close and run for the sheet and the menu | `ItemActionsTarget` storage |

`CrudListViewModelBase` keeps the bindable properties, commands with their `CanExecute` rules, abstract and virtual members,
menu entries, `RefreshAsync`, `HandleBack` and the tap rules, because these coordinate several jobs.
`_totalCount` is written but never read outside one method, so it becomes a local.

### Part 2: view (`MyVocaList/UI/Components/Lists/CrudList/`)

| Type | Job |
|---|---|
| `ListSelectionMirror` (`internal sealed`) | Keeps `SfListView.SelectedItems` and the ViewModel collection equal, with the re-entrancy guard |
| `CrudListSkeleton` (`ContentView`) | Placeholder rows and their pulse; one bindable property, `IsActive` |
| `CrudListConfirmPanel` (`ContentView`) | Content of the confirm sheet |
| `CrudListItemActionsPanel` (`ContentView`) | Content of the item actions sheet, with its button style |

`CrudListView` keeps the two nested sheets, search bar, filter slot, list, empty states, toolbar, FAB and menu.

### Expected size

| File | Today | Estimate |
|---|---|---|
| `CrudListViewModelBase.cs` | 598 | about 300 |
| `CrudListView.xaml.cs` | 487 | about 370 |
| `CrudListView.xaml` | 260 | about 210 |

178 lines of `CrudListView.xaml.cs` declare bindable properties and stay. The estimates are not acceptance criteria.

## Interfaces

Each collaborator that changes bound state defines one narrow internal interface in its own file. Members that are already
public on the base, such as `SelectedCount`, satisfy it directly; the base implements the others explicitly, so its public
surface does not grow.

```csharp
internal interface ICrudListLoadHost<TItem>
{
    string SearchText { get; }
    bool HasMoreItems { get; }
    int LoadedCount { get; }
    Task<(IEnumerable<TItem> items, int totalCount)> FetchPageAsync(int page, int pageSize, string query, CancellationToken ct);
    Task<(IEnumerable<TItem> items, int totalCount)> FetchMoreAsync(int page, int pageSize, string query, CancellationToken ct);
    void RunOnUiThread(Action action);
    void ApplyFirstPage(IReadOnlyList<TItem> rows, bool hasMore, bool endSkeleton);
    void AppendPage(IReadOnlyList<TItem> rows, bool hasMore);
    void SetInitialLoading(bool value);
    void SetRefreshing(bool value);
}

internal sealed class CrudListLoader<TItem>(ICrudListLoadHost<TItem> host, ILogger logger)
{
    public int BeginSkeletonLoad();                                                        // takes a load generation, shows the skeleton
    public Task LoadFirstPageAsync(CancellationToken ct, int? skeletonGeneration = null);  // null = pull-to-refresh
    public Task LoadMoreAsync();                                                           // logs its own failure
}

internal sealed class SearchDebouncer(int delayMilliseconds, ILogger logger)
{
    public void Cancel();                                       // cancels only; the cancelled task disposes its source
    public void Start(Func<CancellationToken, Task> action);    // logs a failure of the action
}

internal interface ICrudListSelectionHost<TItem>
{
    ObservableRangeCollection<TItem> Items { get; }
    ObservableRangeCollection<TItem> SelectedItems { get; }
    bool IsAllSelected { get; }
    bool IsSelectionMode { get; set; }
    int SelectedCount { get; set; }
    void RunOnUiThread(Action action);
}

internal sealed class CrudListSelection<TItem>(ICrudListSelectionHost<TItem> host)
{
    public void Begin(TItem item);
    public void Toggle(TItem item);    // begins a selection when none is active
    public void ToggleAll();
    public void Clear();
}

internal interface ICrudListDeleteHost<TItem>
{
    SheetState ConfirmSheetState { get; set; }
    string ConfirmMessage { get; set; }
    string ConfirmActionText { get; set; }
    string BuildDeleteConfirmMessage(IList<TItem> items);
    Task ExecuteDeleteAsync(IEnumerable<TItem> items);
    void ClearSelection();
}

internal sealed class CrudListDeleteConfirmation<TItem>(ICrudListDeleteHost<TItem> host)
{
    public void Request(IList<TItem> items);
    public Task ConfirmAsync();
    public void Dismiss();
}

internal interface ICrudListItemActionsHost<TItem>
{
    SheetState ItemActionsSheetState { get; set; }
    bool IsItemMenuOpen { get; set; }
    void NotifyItemCommandsCanExecute();
    Task EditFromMenuAsync(TItem item);
    void RequestDelete(IList<TItem> items);
}

internal sealed class CrudListItemActions<TItem>(ICrudListItemActionsHost<TItem> host)
{
    public TItem Target { get; private set; }
    public void OpenSheet(TItem item);    // does not notify CanExecute, as today
    public void OpenMenu(TItem item);     // sets the target, notifies CanExecute, then opens
    public void Close();
    public void ClearTarget();            // called by the base from OnIsItemMenuOpenChanged(false)
    public Task EditAsync();
    public void Delete();
    public Task ExecuteAsync(ItemMenuAction action);
}

internal interface IListSelectionMirrorHost
{
    IList ListSelection { get; }        // SfListView.SelectedItems
    bool IsSelecting { get; }           // the list's SelectionMode is not None
    void RunOnView(Action action);      // inline on the UI thread, dispatched from any other
    void ReportSelectedCount();         // always dispatched; reads the count inside the dispatched action
}

internal sealed class ListSelectionMirror(IListSelectionMirrorHost host)
{
    public void Observe(IList source);                          // swaps the collection subscription, then syncs
    public void SyncFromSource();
    public void RunGuarded(Action action);                      // used when CrudListView changes SelectionMode
    public void ApplyUserChange(IList removed, IList added);    // then reports the count, also when there is no source
}
```

`CrudListLoader` calls every host member that changes bound state inside `host.RunOnUiThread`. The host does not marshal again.

The base predicates for Edit and Delete keep calling `CanEditItem` and `CanDeleteItem` with `ItemActionsTarget`, which
forwards to `CrudListItemActions.Target`.

## Page structure

Unchanged: Artists, People, Songs, Venues and Queue.

## Interaction flows

**First-page load** (visit, search, filter reload, refresh)

1. A load that shows the skeleton takes a load generation and sets `IsInitialLoading`.
2. The loader takes a query generation, resets the page, and reads the search text.
3. Fetch and enumeration run on the thread pool; the debug hold runs alongside and is awaited after.
4. The loader checks cancellation and both generations, then checks both generations again on the UI thread.
5. In one UI block, in today's order: replace rows, `HasMoreItems`, clear selection if any, end skeleton if newest,
   `HasCompletedFirstLoad`, empty states.
6. A load that did not apply its rows ends the skeleton only if it is still the newest.

**First visit:** `InitializeAsync` takes the load generation, yields once, then loads.

**Search keystroke:** empty states notify, the running search is cancelled, a load generation is taken, then the new delay
starts. After the delay the loader runs with that generation and the new token.

**Load-more**

1. If a load-more is running or there are no more rows, only `IsRefreshing` is reset.
2. The next page number, query generation and query are captured, and the page is fetched on the thread pool.
3. If the query is stale, only `IsRefreshing` is reset. Otherwise the current page advances.
4. The UI block checks the query generation again, then appends rows, sets `HasMoreItems` and resets `IsRefreshing`.
5. A failure is logged and resets `IsRefreshing`. The running flag is always released.

**Delete confirmation:** confirm takes the pending action, closes the sheet, then runs the action on the thread pool. The
action deletes, then clears the selection on the UI thread.

**Selection from a tap on the list:** the mirror applies removed and added items to the ViewModel collection under the guard,
then reports the count from inside a dispatched action.

## States

| Subject | State | Leaves it when |
|---|---|---|
| Skeleton | Shown | The newest load that shows it applies, is cancelled or fails → Hidden |
| Skeleton | Hidden | Visit, search keystroke or filter reload → Shown |
| List | Browse | Long-press or checkbox → Selecting |
| List | Selecting | Selected count becomes 0 (clear, back, delete, new rows) → Browse |
| Item actions | Closed | Overflow button in Browse → Menu; long-press in Selecting → Sheet |
| Item actions | Menu or Sheet | Action, dismiss, drag or back → Closed, target cleared |

Integration contracts do not apply: no external service is involved.

## Invariants and postconditions

- Only the newest load that shows the skeleton may end it. Rows always belong to the newest query generation.
- `IsSelectionMode` becomes true before the first item is added.
- Collection changes happen on the UI thread, with one `ReplaceRange` per block.
- Closing the item menu or sheet clears the target; Edit, Delete and page actions read it before closing.
- A change made by the mirror never writes back to its own source.
- The two sheets keep wrapping the whole control, so their overlay covers the search and filter rows.

## Known traps

- **Virtual members in the constructor:** `Items` and `SelectedItems` are abstract and may be null while the base constructor
  runs. Collaborators read them through the host on use, never in their constructor.
- **Background reads:** the search load starts on a thread pool thread. State writes go through `RunOnUiThread`.
- **Pull-to-refresh failure:** today an exception in `RefreshAsync` leaves `IsRefreshing` true. This change keeps that
  behaviour; fixing it is a separate bug.
- **`listView.Scrolling`** stays attached in the constructor through `IParallaxView`; a XAML attribute throws.
- **`x:Reference self` bindings** (12) need their own `x:DataType`, or they inherit the ViewModel type.
- **Two `RelativeSource` bindings** in the `SfBottomSheetMenuItem` style point at `SfButton`. They need `x:DataType` for
  `SfButton`, and the binding check looks them up there.
- **XC0045 is silenced** in `MyVocaList.csproj`, so the build does not report a binding to a missing member, even with
  `x:DataType`. See the binding check decision.

## Key decisions

### Decision: one narrow interface per collaborator
**Chosen approach:** each collaborator owns the interface it needs.
**Alternatives considered:** one shared host interface (joins the five jobs again); passing the base itself (exposes everything).
**Reversibility:** Easily reversible
**Rationale:** tests can use a small fake, and each dependency is visible.

### Decision: a unit test checks the bindings
**Chosen approach:** add `x:DataType` to the four XAML files, plus a test in `Tests/Architecture/` that reads their bindings and
looks each path up on the type it binds to. All 21 ViewModel bindings are already in the interface.
**Alternatives considered:** removing XC0045 from `NoWarn`, which affects every page and is a separate clean-up.
**Reversibility:** Easily reversible
**Rationale:** the check runs with the normal tests and needs no project-wide change.

### Decision: toolbar and FAB stay in `CrudListView`
**Chosen approach:** leave their 20 lines of XAML in place.
**Alternatives considered:** a new component, which needs three forwarded bindable properties and adds more code than it removes.
**Reversibility:** Easily reversible
**Rationale:** the buttons already come from `FloatingToolbar`, which owns that job.

### Decision: keep the unused item menu hooks, remove `OnAfterLoad`
**Chosen approach:** keep `BuildItemMenuActions`, `MenuAction` and `ItemActionsTarget`; remove `OnAfterLoad`.
**Alternatives considered:** removing all unused members.
**Reversibility:** Easily reversible
**Rationale:** the pending Artists and Songs overflow menu items are expected to use the hooks. Nothing overrides `OnAfterLoad`.

### Decision: ViewModel first, view second
**Chosen approach:** part 1 is merged before part 2 starts.
**Alternatives considered:** one combined change.
**Reversibility:** Easily reversible
**Rationale:** tests cover part 1; part 2 needs device checks. A regression points to one part.

## Consumer map and risk

Source: survey of 2027-01-01 with two search methods. Repeat it before each part starts.

| Consumer | What could break | Verification |
|---|---|---|
| `VenuesViewModel`, `VenuesPage` | First page shown at start; its exit sheet wraps the list and handles back after the base | Tests; emulator: cold start, back in each state, exit sheet |
| `PersonsViewModel`, `PeoplePage` | Overflow menu and delete | Tests; emulator: menu Edit and Delete |
| `ArtistsViewModel`, `ArtistsPage` | Filter reload and skeleton | Tests; emulator: change filter during a search |
| `SongsViewModel`, `SongsPage` | `HasCompletedFirstLoad`, reload on return, custom app bar icon | Tests; emulator: open from an artist, return from the form |
| `QueueViewModel`, `QueuePage` | Per-item Edit and Delete rules; feedback message above the list | Tests; emulator: menu on items with and without Edit |
| `CrudListPageBase` | `InitializeAsync`, `HandleBack`, app bar; instrumentation removed | Tests; emulator: navigation and back |
| `ListItemCheckbox`, `ListItemOverflowButton` | Bindings to commands through the page | Emulator: checkbox and overflow button on a row |
| `OverflowMenuButton` | Finds the menu through `IMenuHost` on `CrudListView` | Emulator: menu opens at the row |

**MD3 review (part 2):** no component, token, size, colour or motion changes. The review is the before and after comparison of
REQ-CLSP-10.

## Test plan

Revised on 2027-01-01 for the new rule "Keep the suite small": add a test only for a bug that no other test catches.

- Existing tests run unmodified after every task. They prove most of REQ-CLSP-06 to 09 through the public surface.
- **Before the split,** six tests through the public surface cover the gaps. They pass on today's code and after every task:
  confirm twice, load-more failure and retry, failed first load, select all after more rows, search text of only spaces, and a
  keystroke while an older load is still fetching.
- **With the loader,** two tests cover the second stale check on the UI thread, for the first page and for load-more.
- **With the mirror,** four tests cover both directions, the guard and a replaced source. Nothing tests this today.
- **Binding check:** one test (REQ-CLSP-11).
- Each new test is seen to fail once, by breaking the line it protects, before it is accepted.
- **No unit test:** the panels and the skeleton drawing (emulator comparison), and disposal of cancellation sources (read in the
  review, because a test would only pin the implementation).
- **Emulator:** the same steps on the five lists with the build before and the build after. The "before" build is taken from
  `develop` after the pending `SearchBar` and `FloatingToolbar` changes land, so only this change differs. Emulator attempts are bounded; on
  repeated failure, stop and tell Helder. Final check on Helder's phone.

## Delivery

Code on a task branch in a worktree; specs and task log on `develop`. Each part has its own task, task-log entry and commits.
Part 1 adds one collaborator per commit, so each step builds and passes on its own.
