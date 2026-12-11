---
paths:
  - "**/*.xaml"
  - "**/MyVocaList/UI/**"
---

# UI — loaded when a UI file is used

- Every `ContentPage` declares `SafeAreaEdges="Container"`, or `"All"` when it has text input.
- Dialogs are `SfBottomSheet`; never `DisplayAlert`, `DisplayActionSheet` or `DisplayPromptAsync`.
- Syncfusion first; stock MAUI only when Syncfusion has no equivalent.
- Edit one XAML file, build, fix, then the next.
- A component used by 2+ pages needs its own task and four gates (`component-change-governance.md`).
- Invoke `maui-current-apis` before writing MAUI code.
- Read the one that fits: `.claude/library/crud-pages.md` (list pages), `crud-form-page.md` (forms), `dialogs-validation.md` (dialogs).
