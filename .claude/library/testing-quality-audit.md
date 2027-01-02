# Testing — Quality audit

## Test Quality Audit Checklist

Run on every test file before setting a task to `To Review` and during `/sln-review`. Fix any failed item first.

### For each test method

- [ ] Name is `{Method}_{Context}_{Expected}`
- [ ] Seen failing before the implementation was written (or Tester/Builder split used)
- [ ] Catches a bug no other test catches
- [ ] One behaviour asserted, with all its related asserts in the same test
- [ ] Not a copy of another test with other input (make it a `[Theory]` row)
- [ ] `Verify` only where the call is the outcome
- [ ] User-facing behaviour carries an `// [AC] REQ-XXX-YY` comment
- [ ] That AC ID exists in `requirements.md`
- [ ] No `Thread.Sleep`; use `await Task.Delay` or `TaskCompletionSource`
- [ ] No private-state assertions; public interface only
- [ ] Arrange/Act/Assert visible, separated by blank lines

### For each test class

- [ ] No shared mutable state; each `[Fact]` is independent
- [ ] Repository tests use real SQLite, not the EF in-memory provider
- [ ] Service tests use Moq; no real repositories or DB
- [ ] Traceability matrix in the task-log for user-facing feature tests
