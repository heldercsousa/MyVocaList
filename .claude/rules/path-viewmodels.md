---
paths:
  - "**/*ViewModel*.cs"
---

# ViewModels — loaded when a ViewModel file is used

- No business logic: it belongs in Services.
- List screens derive from `MyVocaList/UI/ViewModels/CrudListViewModelBase.cs`; never hand-roll loading, threading or the shimmer.
- Any screen that loads data follows `.claude/library/code-style-reference.md § Loading Pattern`.
- One `ReplaceRange` per `RunOnUiThread` block, no LINQ or service calls inside it; clear selection after reload.
- Never call `Shell.Current` from code a test reaches; navigate through an interface.
