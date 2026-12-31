# Dialogs & Validation Rules

## Non-Negotiable: No Native Dialogs
NEVER use:
- `DisplayAlert()`
- `DisplayActionSheet()`
- `DisplayPromptAsync()`

All user confirmation and input collection must use Syncfusion `SfBottomSheet`.

## BottomSheet Patterns

| Sheet | Reference |
|---|---|
| Confirm / destructive action on a page | `MyVocaList/UI/Pages/Venues/VenuesPage.xaml` (exit sheet) |
| Confirm sheet + item actions on CRUD lists (owned by the shell) | `MyVocaList/UI/Components/CrudListView.xaml` |
| Unsaved-changes question on forms | `MyVocaList/UI/Components/Sheets/UnsavedChangesSheet.xaml` |

`SfBottomSheet` hosts the page body in `Content` and the panel in `BottomSheetContent`, so it wraps the content it must cover.

## When to Use BottomSheet vs. Shell Navigation Form

| Scenario | Pattern |
|----------|---------|
| Confirm / destructive action (delete, clear) | BottomSheet (stays on same page) |
| Add / Edit form with text input | Shell navigation page with `SafeAreaEdges="All"` + `ScrollView` |

Reason: BottomSheets conflict with the soft keyboard on Android — the keyboard can cover input fields inside the sheet. A dedicated navigation page with `SafeAreaEdges="All"` handles keyboard avoidance natively.

Form page pattern: `crud-form-page.md`; reference page `MyVocaList/UI/Pages/Venues/VenueFormPage.xaml`.

## Form Validation Standard

> **The single validation standard. Every current and future form page follows it.** References: **Venue form**
> (single field), **Person form** (multi-field; Songs and Artists copy it). Source:
> `Docs/Management/DevCycleCraft/ui-form-validation-guide/`. Validation rules live in `Validate<Field>Input`
> service methods, never in ViewModels or pages.

### Validation timing — blur first, keystroke on error, submit as safety net

"Punish late, reward early", per field:

1. **On blur** (`Unfocused`): if the field is **dirty**, run its service validator and set `HasError`/`ErrorText`. Never fire on a *pristine* field the user only tabbed through; Save catches untouched required fields.
2. **While in error:** re-validate on every keystroke so the error clears as soon as it is fixed. Never validate on keystroke a field that is *not yet* in error.
3. **On Save:** re-run **all** field validators plus cross-field / uniqueness / DB checks (duplicate name, email taken, confirm password, inventory). A service failure maps back to the field's `HasError`/`ErrorText`.

**Error messages are specific and actionable** (e.g. "Name must be 30 characters or fewer"), never a bare "Invalid".

#### Decision table — field type → when it validates

| Field type | Blur (dirty) | Keystroke while in error | Debounced keystroke (~500 ms) | Submit |
|------------|:---:|:---:|:---:|:---:|
| Standard field (name, email, masked date) | ✅ validate | ✅ clear-on-fix | — | ✅ safety net |
| Guidance-only (character counter, strength meter) | — | — | ✅ guidance | — |
| Availability / uniqueness (username, duplicate name) | — | — | ✅ guidance + pending indicator | ✅ authoritative check |
| Cross-field (confirm-password, inventory) | — | — | — | ✅ only |

Async guidance/availability checks show a **pending indicator** and debounce ~500 ms.

#### Anti-patterns — forbidden as the primary channel

- **Wall of Red:** validating only on Submit and listing all errors.
- **Impatient Teacher:** validating every keystroke before the field is in error.
- **Native dialog, summary banner or snackbar** for a field error (snackbar is for non-blocking feedback only).

### Wiring the pattern (ViewModel + XAML)

**References:** `VenueFormPage.xaml` + `.xaml.cs` + `MyVocaList/UI/ViewModels/VenueFormViewModel.cs` (single field), `PersonFormPage.xaml` (multi-field).

- **Service (business logic — required):** one `Validate<Field>Input` method per field.
- **ViewModel:** `<Field>HasError` / `<Field>ErrorText` plus a dirty flag; `Validate<Field>Command` skips a pristine field; the property-changed hook re-validates only while the field is already in error. No business rules here.
- **XAML:** `SfTextInputLayout` binds `HasError` / `ErrorText`; the inner input raises the MAUI `Unfocused` event, and the code-behind forwards it to `Validate<Field>Command`.

### Error surfacing — inline only

- Every validation error shows **inline, under the field**, via `SfTextInputLayout` `HasError` + `ErrorText`.
- Each field has its own `Validate<Field>Input` and `HasError`/`ErrorText`. Never route one service message to a field by substring matching.

### Masked inputs — dates

- **Masks are mandatory and never persisted.** Separators (`/`) are applied in the UI only; the DB stores a
  date type and the value is re-formatted on display. The user manipulates only the day/month/year numbers.
- **Locale-driven format:** do **not** hard-code a single date format. Localization is currently disabled; see `theme-locale.md § Locale`.
- **Birthday (day/month, no year):** two drop-downs, no year — see `PersonFormPage.xaml`.

### Integer inputs

> **Spec-incomplete — escalated to Helder.** The requirements doc's Integer section ends with
> `<TODO> - complete Integer and append any` (`01-ui-form-validation-guide.md`). Do **not** author integer
> validation rules until Helder completes that section — no rules are invented here. (Traceability item R10.)

## Character Counter Pattern

Shown when input is near max length. Reference: `VenueFormPage.xaml` (label with `DataTrigger`s) and `VenueFormViewModel.UpdateCharacterCounter`; the thresholds live in the service (`ShouldShowCharacterCounter`, `GetCharacterCounterInfo`).

## Snackbar (non-blocking feedback)

Success/error feedback that does not block the user goes through `ISnackbarComponent` (`MyVocaList/UI/Components/SnackbarComponent.cs`).

## BottomSheet State Management

The ViewModel owns a `SheetState` (`MyVocaList/UI/ViewModels/SheetState.cs`); XAML binds `SfBottomSheet.State` and `IsOpen` to it through the converters used in `CrudListView.xaml`. A close by drag that must reach the ViewModel is forwarded from `StateChanged` in code-behind.
