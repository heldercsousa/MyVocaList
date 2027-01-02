# Testing — Layout, patterns, naming, what to test

## Test Project Structure

`Tests/MyVocaList.Tests.csproj`. TFM is `net10.0` only (not `net10.0-android`), so tests run on the desktop host. Shared usings: `Tests/GlobalUsings.cs`.

| Folder | Holds |
|--------|-------|
| `Tests/Unit/<Services\|ViewModels\|Domain\|Components\|...>/` | Unit tests; Moq for dependencies |
| `Tests/Integration/<Repositories\|Services\|UnitOfWork\|Migrations>/` | Real SQLite temp DB |
| `Tests/Architecture/` | Structural guards |
| `Tests/Infrastructure/` | Shared helpers and fakes |

## Test Types

- **Service** (validation, tuple returns, entity mapping; no EF Core or SQLite): copy `Tests/Unit/Services/VenueServiceTests.cs`.
- **ViewModel** (commands, `CanExecute`, property chains, empty-state flags): copy `Tests/Unit/ViewModels/CrudListViewModelBaseTests.cs`. Do not test XAML bindings, `Shell.Current` or third-party control behaviour. Navigation commands are verified on the emulator.
- **Repository** (queries, pagination, indexes, collation, constraints, cascades, entity configuration): copy `Tests/Integration/Repositories/VenueRepositoryTests.cs`. Get the context from `Tests/Infrastructure/TestDbContextFactory.cs`; never build `AppDbContext` options by hand. Never call `ClearAllPools()` or `EnsureDeleted()`: parallel test classes still use those handles (`Tests/Infrastructure/SqliteTestDatabase.cs`).

## Naming Conventions

- Class: `{Subject}Tests` (`VenueServiceTests`).
- Method: `{Method}_{Context}_{Expected}` (`AddAsync_ValidVenue_PersistedAndReturnedById`). All three parts are required; no `Test1` or `CreateVenue_Works`.

## What to Test

| Layer | Test | Skip |
|---|---|---|
| **Service** | Validation, business rules, tuple return values, error messages | Framework plumbing, DI wiring |
| **ViewModel** | Command execution, state after commands, derived properties (`AppBarTitle`, `IsEmpty*`), `CanExecute` gates | XAML bindings, `Shell.Current` calls, third-party control state |
| **Repository** | CRUD, search/filter queries, unique constraints, EF configuration | Migrations that only change the schema, DTO mapping done by services, plain add/get/update |

- **Service:** each rule a user would notice has a test. Its inputs are rows of one `[Theory]`; a branch already proven by a domain or repository test is not tested again.
- **ViewModel:** test what the view observes, not how the ViewModel calls services.
- **Repository:** every method with a filter, sort or page parameter needs a test that proves it is applied. A migration that moves user data keeps one test.
