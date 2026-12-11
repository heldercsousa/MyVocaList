---
paths:
  - "**/Infra/**"
---

# Infrastructure — loaded when an Infra file is used

- Search and uniqueness use DB collation (`.UseCollation(CollationConstants.Default)`, `EF.Functions.Collate`); never `ToLowerInvariant`, `RemoveDiacritics` or `*Normalized` columns.
- `AppDbContext.cs` and `Migrations/*` take one writer at a time.
- SQLite quirks (migration lock, first-run tables, sync-async freeze): `.claude/library/constraints-reference.md § EF Core / SQLite`.
- Adding or changing an index: `.claude/library/database-indexing.md`.
- Repository example: `Infra/Repository/ArtistRepository.cs`.
