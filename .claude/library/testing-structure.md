# Testing — Reference — Test project structure (csproj deltas, GlobalUsings)

> Section file split from `testing-reference.md` on 2026-07-14 (token-scoped reads). Index + provenance: `testing-reference.md`. Never-miss rules: `.claude/rules/testing.md`.

## Test Project Structure

### Project: `Tests/MyVocaList.Tests.csproj`

| Folder | Holds |
|--------|-------|
| `Tests/Unit/<Services\|ViewModels\|Domain\|Components\|...>/` | Unit tests; Moq for dependencies |
| `Tests/Integration/<Repositories\|Services\|UnitOfWork\|Migrations>/` | Real SQLite temp DB |
| `Tests/Architecture/` | Structural guards |
| `Tests/Infrastructure/` | Shared helpers (`TestDbContextFactory`, `SqliteTestDatabase`, fakes) |

### .csproj — project-specific deltas only

Generic test-project setup → **`maui-unit-testing` skill § Test Project Setup**. MyVocaList-specific facts (versions and references: read the `.csproj`):

- **TFM is `net10.0` only** (NOT `net10.0-android`) so tests run on the desktop host.
- Shared usings live in `Tests/GlobalUsings.cs`.

---
