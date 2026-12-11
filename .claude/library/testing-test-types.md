# Testing — Reference — Test types — Service, ViewModel, Repository + TestDbContextFactory

> Section file split from `testing-reference.md` on 2026-07-14 (token-scoped reads). Index + provenance: `testing-reference.md`. Never-miss rules: `.claude/rules/testing.md`.

## Test Types

### 1. Unit Tests — Services

**What:** Business logic in `MyVocaList.Services`. Mock all repository interfaces.
**Scope:** Validation, tuple return values (success/message), entity mapping.
**Do NOT:** Spin up EF Core, connect to SQLite, or test the repository implementation here.

Pattern to copy: `Tests/Unit/Services/VenueServiceTests.cs` (read it for the current constructor, limits and method names; none are restated here).

### 2. Unit Tests — ViewModels

**What:** ViewModel commands, state transitions, notification of derived properties.
**Scope:** Commands (`ExecuteAsync`, `CanExecute`), ObservableProperty chains, empty-state flags.
**Do NOT:** Test XAML bindings, Shell navigation directly (mock via interface), or third-party control behavior.

Generic scaffolding (mock fields + `CreateSut()` factory, `[Fact]`/`[Theory]`, command-execution pattern, mocking MAUI services table) → **`maui-unit-testing` skill § ViewModel Testing Pattern**. Project-specific test targets for MyVocaList list ViewModels:

- `InitializeAsync` with an empty service result must set `IsEmptyNoVenues` true, `IsEmptyNoResults` false, `IsInitialLoading` false (empty-state flag family — every CRUD list VM has the equivalent trio).
- `OnSelectionChanged(n)` drives the derived-state family: `CanDeleteSelected`/`IsSelectionMode` gates and `AppBarTitle` ("1 selected" at n=1; the page title, e.g. "Venues", at n=0).
- Service mocks return the project's paged-tuple shape, e.g. `.ReturnsAsync((Enumerable.Empty<VenueListItemDto>(), 0))`.

**ViewModel test constraints:**
- `Shell.Current` must NOT be called from tested methods. Commands that navigate must be excluded from unit tests unless `Shell.Current` is mocked (impractical). Test state transitions only; navigation commands are integration-tested via emulator.
- `Task.Yield()` inside `InitializeAsync` is fine — `await task` in tests resolves it correctly.

### 3. Integration Tests — Repositories

**What:** Real EF Core + SQLite temp DB. Verifies queries, indexes, collation, and entity configurations.
**Scope:** CRUD, search queries, pagination, unique constraint violations, cascade behavior.
**Do NOT:** Mock the DbContext or repository. The whole point is to test the real implementation.

Pattern to copy: `Tests/Integration/Repositories/VenueRepositoryTests.cs`.

### Infrastructure: `TestDbContextFactory`

Use `Tests/Infrastructure/TestDbContextFactory.cs` as is; never build `AppDbContext` options by hand in a test.

> **Why real SQLite and not in-memory provider?** SQLite has LIKE collation quirks (`EF.Functions.Collate`) that in-memory EF doesn't replicate. Repository tests must use real SQLite to catch collation bugs.

---
