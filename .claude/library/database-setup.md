# Database Setup & Schema Synchronization

> Update this file whenever the database provider changes (see Maintenance).

## Current Database Solution

- **Provider:** SQLite via EF Core; migrations in `Infra/Migrations/`.
- **Tests:** real SQLite temp files via `TestDbContextFactory`.
- **MCP query database:** `.claude/MyVocaList.db`. The app's own DB lives on the device and is migrated at startup.

## Initial Setup (Fresh Clone)

```bash
dotnet restore
dotnet ef database update -p Infra -s Infra --connection "Data Source=<absolute repo path>/.claude/MyVocaList.db"
dotnet test Tests/MyVocaList.Tests.csproj
```

## Adding a New Migration

```bash
dotnet ef migrations add MigrationDescription -p Infra -s Infra
dotnet ef database update -p Infra -s Infra --connection "Data Source=<absolute repo path>/.claude/MyVocaList.db"
dotnet test Tests/MyVocaList.Tests.csproj
```

**Traps:**
- The app project (`MyVocaList`) cannot be the EF startup project: it targets `net10.0-android` and has no desktop `deps.json`. Use `-s Infra`, which has a design-time factory (`Infra/AppDbContextFactory.cs`).
- EF resolves a relative `Data Source` against `Infra/`, so a relative path fails with `SQLite Error 14: unable to open database file`. Always use an absolute path.

## How Tests Guarantee Current Schema

`Tests/Infrastructure/TestDbContextFactory.cs` gives each test a unique temp-file SQLite database (not in-memory) with `CollationInterceptor`. The test creates the schema from the current model or migrations, so no manual sync is needed.

## SQLite MCP Database Synchronization

- A `PostToolUse` hook in `.claude/settings.json` runs `.claude/scripts/sync-mcp-db.ps1` after any `dotnet ef database update`. It prints `SQLite MCP DB synced…` or `SQLite MCP DB sync FAILED…` and never blocks.
- If the hook does not run, run the `database update` command above (when the hook works, its second run is a no-op).
- A stale schema makes MCP queries fail or return wrong results.
- **Collation limitation:** the SQLite MCP server does not register `NOCASE_NOACCENT`, so queries touching collated columns fail with `no such collation sequence`. Use Python `sqlite3` with `create_collation('NOCASE_NOACCENT', …)`.

## Verification Checklist

After any migration change:

```bash
dotnet build
dotnet test Tests/MyVocaList.Tests.csproj
dotnet ef migrations has-pending-model-changes -p Infra -s Infra
# pending migrations are marked "(Pending)"
dotnet ef migrations list -p Infra -s Infra --connection "Data Source=<absolute repo path>/.claude/MyVocaList.db"
```

## Maintenance: When Database Solution Changes

Spec the new solution in `Docs/Management/` first. Then change these together, verify tests on a fresh clone, and commit them in one migration commit:
- `Infra/` migration code and config
- `TestDbContextFactory.cs` (provider, temp DB)
- `.claude/settings.json` hook and `.claude/scripts/sync-mcp-db.ps1`
- `.claude/.mcp.json` SQLite MCP entry (update or remove)
- this file (primary authority: provider, connection string, commands, test DB, MCP sync, checklist); `README.md` keeps only its link
