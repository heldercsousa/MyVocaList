# Database Indexing Rules

## The Rule

Every field used in a `WHERE` clause, `ORDER BY`, `JOIN`, or search filter **must** have an explicit index declared in the entity's EF Core `IEntityTypeConfiguration<T>` class. No exceptions.

A missing index on a searched field is a silent performance bug — SQLite does a full table scan and gives no warning.

---

## Index types and live examples (`Infra/EntityEFConfig/`)

| Need | Copy from |
|------|-----------|
| Searched or sorted field; unique nullable field (SQLite allows many `NULL` rows under `UNIQUE`) | `PersonConfiguration.cs` |
| Filtered (partial) unique index | `QueueEntryConfiguration.cs` |
| Expression index EF cannot express (raw SQL in a migration; table rebuilds drop it) | note at the end of `PersonConfiguration.cs` |

Name every index explicitly with `HasDatabaseName`: `IX_{TableName}_{FieldName(s)}`.

---

## Collation and Search

Text searched or compared for uniqueness gets its collation in the entity configuration, and queries apply `CollationConstants.Default` through `EF.Functions.Collate` on both operands (live example: `Infra/Repository/ArtistRepository.cs`). No normalized shadow columns and no C#-side normalization (`constraints-registry.md § EF Core / SQLite`).

---

## Required vs Optional Fields in EF Configuration

With nullable reference types **disabled** (project-wide), EF cannot infer nullability from C# types. Always declare explicitly:

Call `.IsRequired()` or `.IsRequired(false)` on every property.

Never rely on EF defaults when nullable reference types are disabled — the defaults are unpredictable.

---

## Checklist for New Entities

When adding a new entity or field, verify:

- [ ] Every field used in a `WHERE` or `ORDER BY` has an `HasIndex(...)` entry
- [ ] Unique constraints use `.IsUnique()`
- [ ] Nullable unique fields use `.IsRequired(false)` + `.IsUnique()`
- [ ] Conditional uniqueness uses `.HasFilter(...)`
- [ ] All index names are explicit via `.HasDatabaseName(...)`
- [ ] Searched text columns call `.UseCollation(CollationConstants.Default)`; search queries use `EF.Functions.Like` + `EF.Functions.Collate` (not `.StartsWith()`, `.Contains()`, or `==`)
- [ ] Required fields have `.IsRequired()`; optional fields have `.IsRequired(false)` — never implicit
