---
paths:
  - "**/Tests/**"
---

# Tests — loaded when a test file is used

- Repository tests run on real SQLite (temp file) through `Tests/Infrastructure/TestDbContextFactory.cs`; never the EF in-memory provider, never a mocked `DbContext`.
- Service tests use Moq, no database. ViewModel tests never touch `Shell.Current`.
- First comment line of a behaviour test: `// [AC] REQ-XXX-NN: <criterion>`; one AC per test.
- While making a test pass, edit production code only.
- Copy the shape of: `Tests/Unit/Services/VenueServiceTests.cs`, `Tests/Integration/Repositories/VenueRepositoryTests.cs`.
- Structure and naming detail: `.claude/library/testing-reference.md`.
