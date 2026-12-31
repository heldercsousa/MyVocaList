# Testing — Tester/Builder split and TDD workflow

## Tester/Builder Role Separation

Dispatch test writing and implementation as separate tasks. One agent writing both tends to fit the tests to the code instead of the spec.

1. **Tester** writes all tests for the task, confirms they compile and fail (Red), commits and exits. No implementation.
2. **Builder** reads the committed tests, writes only enough code to pass them (Green) and exits. It does not modify tests (`testing.md § Builder Must Not Modify Tests`).
3. **Refactor** is an optional third pass that changes neither tests nor behaviour.

### Dispatch pattern

```
Wave A: Tester subagent
  Input: spec (requirements.md, design.md), task description
  Output: committed failing tests, task-log status = "Red — tests written"

Wave B: Builder subagent
  Input: failing tests from Wave A, spec files
  Output: committed passing implementation, task-log status = "To Review"
```

## TDD Workflow

Red → Green → Refactor, with `dotnet test Tests/MyVocaList.Tests.csproj`.

**Single-agent session:** one test at a time; each must be seen to fail before its implementation is written. Never write all tests in a batch first. The Tester/Builder split is the exception: the Tester writes the whole set and confirms all fail.
