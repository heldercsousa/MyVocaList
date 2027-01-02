# Code Style Reference

> Loaded via the `myvocalist-coding` skill or `.claude/rules/code-principles.md`. English only. Generic C#/.NET guidance: the `workflow.md` Rule 6 sources.

## Contents

- [XML Documentation Comments](#xml-documentation-comments)
- [Nullable Reference Types — DISABLED](#nullable-reference-types--disabled)
- [C# Style](#c-style)
- [Service Return Patterns](#service-return-patterns)
- [Exception Handling](#exception-handling)
- [Global Usings](#global-usings)
- [Pagination](#pagination)
- [DI Registration Conventions](#di-registration-conventions-mauiprogramcs)
- [UI Thread Performance — ObservableRangeCollection](#ui-thread-performance--observablerangecollection)
- [Loading Pattern — Lists and Data Loads](#loading-pattern--lists-and-data-loads)
- [Static Analysis Suppressions](#static-analysis-suppressions)

## XML Documentation Comments

- Document `<summary>`, `<param>` and `<returns>` on the interface method; the interface is the source of truth.
- Implementations use `<inheritdoc />`; never duplicate or rephrase the interface comment. `<remarks>` may be added for implementation notes. Example: `Services/ArtistService.cs`.

## Nullable Reference Types — DISABLED

`Directory.Build.props` sets `<Nullable>disable</Nullable>`, but each `.csproj` overrides it to `enable` with warnings suppressed (CS8618, CS8601, CS8603, CS8604, CS8625, CS8602, etc.). Analysis is on but lenient. This is deliberate; do not "fix" it with stricter checking.

- Do NOT add `?` to reference types or `!` beyond what already exists.
- Do NOT add `= string.Empty` initializers or null guards only to satisfy the analyzer (guards for real nulls are fine).
- Do not change the suppressed warning sets without discussing it first.

## C# Style

### Design Principles / Modern C#
- `record` for DTOs and value objects (example: `Contracts/DTOs/ArtistProfileDto.cs`).

### Naming
- `IVenueService` / `VenueService`, `IVenueRepository` / `VenueRepository`.
- List-page ViewModels are plural (`VenuesViewModel`).
- Commands: verb + noun + `Command` (`AddVenueCommand`). Async methods: `VerbNounAsync`.

### Projects and folders
- Each layer project lives in a folder named after its layer only. The project file, assembly and root
  namespace keep the `MyVocaList.` prefix:

  | Folder | Project file | Root namespace |
  |--------|--------------|----------------|
  | `Domain/` | `MyVocaList.Domain.csproj` | `MyVocaList.Domain` |
  | `Contracts/` | `MyVocaList.Contracts.csproj` | `MyVocaList.Contracts` |
  | `Services/` | `MyVocaList.Services.csproj` | `MyVocaList.Services` |
  | `Infra/` | `MyVocaList.Infra.csproj` | `MyVocaList.Infra` |
  | `Extensions/` | `MyVocaList.Extensions.csproj` | `MyVocaList.Extensions` (e.g. `MyVocaList.Extensions.Strings`) |
  | `MyVocaList/` | `MyVocaList.csproj` (MAUI app) | `MyVocaList` |
  | `Tests/` | `MyVocaList.Tests.csproj` | `MyVocaList.Tests` |

- A new layer project follows the same rule: folder `<Layer>/`, project `MyVocaList.<Layer>.csproj`.
  A `ProjectReference` uses the folder path, e.g. `..\Extensions\MyVocaList.Extensions.csproj`.
- The `Extensions/` project holds extension methods shared by more than one layer (string trimming
  used by Services, Infra and the app). The app's own `MyVocaList/Extensions/` folder (DI
  registration, logging setup, XAML markup extensions) is a different thing: it is app-only code,
  even though it also uses the `MyVocaList.Extensions` namespace.

### Async
- Always `async/await` for I/O; never `.Result` or `.Wait()`.
- `CancellationToken` on all async service methods.
- `Task.Run` is acceptable for ViewModel debounce (`MyVocaList/UI/ViewModels/CrudList/SearchDebouncer.cs`).

### ViewModel Pattern (CommunityToolkit.Mvvm)
Derive from `ViewModelBase` (UI-thread helpers); use source-generated `[ObservableProperty]` and `partial void On…Changed`. Example: `MyVocaList/UI/ViewModels/CrudListViewModelBase.cs`.

## Service Return Patterns

Operations that can fail return tuples: `(success, message)`, `(success, message, entity?)` or `(isValid, message)`. Example: `Domain/ServicesInterfaces/IVenueService.cs`.
Never throw for expected business failures (name too long, duplicate, etc.); return `(false, message)`.

## Exception Handling

### GlobalExceptionHandler (Services project)
`Services/GlobalExceptionHandler.cs` logs unhandled, unobserved-task and Android exceptions. Do NOT add try-catch for what it will catch; let unexpected exceptions bubble up with full context.

### Allowed try-catch patterns
1. **Cancellation** (`OperationCanceledException`): ignore silently.
2. **Disposal races** on `CancellationTokenSource`: ignore. 1 and 2: `MyVocaList/UI/ViewModels/CrudList/SearchDebouncer.cs`.
3. **First-run DB table absence**: ignore, with a comment (`MyVocaList/App.xaml.cs`, `MigrateAsync`).
4. **Error recovery with logging**: `LogError` with context, then recover (`MyVocaList/UI/ViewModels/CrudList/CrudListLoader.cs`, load-more).

**Never** swallow errors silently in any other case.

## Global Usings

Current lists: `Directory.Build.props` and each project's `GlobalUsings.cs`. A using needed by 2+ types in one project goes in that project's `GlobalUsings.cs`; one needed by 2+ projects goes in `Directory.Build.props`.

## Pagination

`AppPagination.DefaultPageSize = 20` (`MyVocaList.Contracts`) is the **single source of truth** for page size. Never declare a local `const int PageSize` or hardcode `20`.

## DI Registration Conventions (MauiProgram.cs)

- `AddSingleton`: AppShell, AppShellViewModel, ISnackbarComponent (shared state).
- `AddScoped`: repositories, services by default. A service that keeps in-memory state across scopes is a singleton and opens its own scope (`IQueueUndoService`).
- `AddTransient`: pages, ViewModels (new instance per navigation).

## UI Thread Performance — ObservableRangeCollection

`ReplaceRange` and `ClearRange` fire `CollectionChanged(Reset)`, and each `Reset` re-renders the whole list.

- Never call `ReplaceRange` more than once per `RunOnUiThread` block: two render passes risk an ANR.
- After a refresh or search, **clear selection** (`ClearRange` + `SelectedCount = 0`); never restore it with `ReplaceRange` (second `Reset`, confusing UX across a reload).
- Mutations that belong together go in one `RunOnUiThread` call, holding only collection operations and property assignments: no LINQ, no service calls.

Example: how `MyVocaList/UI/ViewModels/CrudList/CrudListLoader.cs` applies a loaded page.

## Loading Pattern — Lists and Data Loads

> Helder, 2026-11-17: the way the lists load is the app pattern "whenever a list is loaded", for every
> current and future list, so that no agent bypasses it. Specs: REQ-SLD-32 to 34 (song form),
> `Docs/Management/BusinessFeatures/cross-cutting/changes/2026-11-17-debug-builds-hold-the-loading-shimmer-for-a-while/` (REQ-DLH-01 to 05).

**Lists — never hand-roll loading.**
- Every list ViewModel derives from `CrudListViewModelBase<TItem>` and overrides only `FetchPageAsync` / `FetchMoreAsync` (one service call each, passing the `CancellationToken`). Every list page derives from `CrudListPageBase` and uses `CrudListView`.
- The base owns: the fetch inside `Task.Run` (Microsoft.Data.Sqlite runs "async" calls synchronously, so a direct await freezes the UI thread), the 400 ms search debounce, the shimmer flag bound by `CrudListView`, result application in one `RunOnUiThread` block, and the debug-build hold. A list that needs other loading behaviour changes the base in its own task — never a copy in the derived class.
- Shimmer: shown whenever the list replaces its rows (first load, later visit, search, filter reload) until the new rows are applied, in **every build**. Pull-to-refresh keeps the `SfPullToRefresh` indicator and load-more keeps the list load-more indicator; neither shows the shimmer.

**Any other screen that loads data before it can be used** (an edit form, a picker):
- The service call runs off the UI thread (`Task.Run`); a loading flag is set before it and cleared only after the results are applied on the UI thread (`RunOnUiThreadAsync`); the page shows an `SfShimmer` (or the loading control of that screen) bound to the flag.
- Commands that would write (Save) do nothing while the flag is true. A failed load is caught, logged, shown with a message, and the screen navigates back — it never stays open half-filled.
- Tests wait for the load to end (`WaitUntilAsync(() => !vm.IsXxxLoading)` or an exposed load task), never `Task.Yield()` alone.

**Field searches** (autocomplete, remote APIs): the search runs off the UI thread and the field shows that a search is running. Pending item: `Docs/Management/BusinessFeatures/artists-songs/changes/2026-11-17-remote-and-local-field-searches-show-a-loading-indicator/`.

**Debug-build hold:** in debug builds only, the app start-up sets a minimum loading time (1,500 ms) so the shimmer can be checked; release builds compile no hold; unit tests run with no hold. New loads that show a shimmer use the same hold, never their own delay.

## Static Analysis Suppressions

**Never add a new suppression** (`#pragma warning disable`, `[SuppressMessage]`, `// ReSharper disable`) without:
1. A comment saying why (one sentence minimum).
2. If temporary, an expiry comment: `// TODO: Remove after [condition]`.
3. An entry in `.claude/exception-registry.md` if it suppresses a constitutional rule.

The nullable suppressions in `Directory.Build.props` are pre-approved; do not add to that list without architecture review.
If a warning cannot be fixed without suppressing it, log `blocked: spec gap` and stop.
