# CRUD Page Design Laws — Form Page — laws and variants

> Index + never-miss rules: `crud-pages.md`.

> **Loading pattern (mandatory, Helder 2026-11-17):** an edit form loads its record off the UI thread behind a loading flag and an `SfShimmer`, ignores Save while loading, and closes with a message on a failed load — `code-style-reference.md § Loading Pattern — Lists and Data Loads`.

## Form Page — Laws and Variants

### Law
Add/Edit forms are always separate Shell navigation pages. Never use a `BottomSheet` for a form that accepts keyboard input: the keyboard covers the sheet on Android.

### Standard layout
`SafeAreaEdges="All"` + `ScrollView` handles keyboard avoidance. Example: `MyVocaList/UI/Pages/Songs/SongFormPage.xaml`.

### Save/Cancel placement (full-screen forms)

**Law:** Save is a native Shell `ToolbarItem` in the top app bar's trailing slot, never an in-body button. The native back button is the sole dismiss/discard action; no in-body Cancel. Example: `SongFormPage.xaml`.

Why: Cancel is redundant with back on a full screen (bottom sheets/modals keep in-sheet Save/Cancel), and MD3 full-screen-dialog guidance puts Save in the top app bar. Trail: `Docs/Management/DevCycleCraft/crud-form-action-pattern/design.md`.

**Currently non-compliant:** `ArtistFormPage`, `PersonFormPage`, `VenueFormPage` still have inline Cancel+Save, pending a bottom-sheet/modal conversion decision (BACKLOG rows 43-45). Tracked separately; not a bug. If a conversion is declined, migrate that form to `ToolbarItem` as a follow-up task.

### Validation (law)
Follow the **Form Validation Standard** in `dialogs-validation.md` (single source): validate on blur, switch to keystroke once in error, Save as safety net for cross-field / uniqueness / DB checks. Errors are inline per field (`HasError`/`ErrorText`), never a summary, dialog or snackbar. Rules live in `Validate<Field>Input` service methods, not in ViewModels or pages.

### Never
- `DisplayAlert`, `DisplayActionSheet` or `DisplayPromptAsync` for validation or confirmation.
- Validate on Save only (the "Wall of Red").
- `FloatingToolbar` on a form page: the keyboard hides it on Android.
