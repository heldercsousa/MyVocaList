# Database Indexing Rules

## The Rule

Every field used in a `WHERE` clause, `ORDER BY`, `JOIN`, or search filter **must** have an explicit index declared in the entity's EF Core `IEntityTypeConfiguration<T>` class. No exceptions.

A missing index is silent: SQLite scans the whole table without warning.

## Index types and live examples (`Infra/EntityEFConfig/`)

| Need | Copy from |
|------|-----------|
| Searched or sorted field; unique nullable field (SQLite allows many `NULL` rows under `UNIQUE`) | `PersonConfiguration.cs` |
| Filtered (partial) unique index | `QueueEntryConfiguration.cs` |
| Expression index EF cannot express (raw SQL in a migration; table rebuilds drop it) | note at the end of `PersonConfiguration.cs` |

Name every index explicitly with `HasDatabaseName`: `IX_{TableName}_{FieldName(s)}`.

## Collation and Search

Text searched or compared for uniqueness gets its collation in the entity configuration, and queries apply `CollationConstants.Default` through `EF.Functions.Collate` on both operands (live example: `Infra/Repository/ArtistRepository.cs`). No normalized shadow columns and no C#-side normalization (`constraints-registry.md § EF Core / SQLite`).

## Required vs Optional Fields in EF Configuration

Nullable reference types are disabled, so EF cannot infer nullability: call `.IsRequired()` or `.IsRequired(false)` on every property; never rely on defaults.

## Checklist for New Entities

- [ ] Every `WHERE` / `ORDER BY` / `JOIN` / search field has `HasIndex(...)` with explicit `HasDatabaseName`
- [ ] Unique: `.IsUnique()`; nullable unique: also `.IsRequired(false)`; conditional: `.HasFilter(...)`
- [ ] Searched text columns: `.UseCollation(CollationConstants.Default)`; queries use `EF.Functions.Like` + `EF.Functions.Collate` (not `.StartsWith()`, `.Contains()` or `==`)
- [ ] Every property has `.IsRequired()` or `.IsRequired(false)`
