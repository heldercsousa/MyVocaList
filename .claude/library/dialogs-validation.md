# Dialogs & Validation Rules

## Non-Negotiable: No Native Dialogs
NEVER use:
- `DisplayAlert()`
- `DisplayActionSheet()`
- `DisplayPromptAsync()`

All user confirmation and input collection must use Syncfusion `SfBottomSheet`.

---

## BottomSheet Patterns

Read the live code instead of copying samples:

| Sheet | Reference |
|---|---|
| Confirm / destructive action on a page | `MyVocaList/UI/Pages/Venues/VenuesPage.xaml` (exit sheet) |
| Confirm sheet + item actions on CRUD lists (owned by the shell) | `MyVocaList/UI/Components/CrudListView.xaml` |
| Unsaved-changes question on forms | `MyVocaList/UI/Components/Sheets/UnsavedChangesSheet.xaml` |

`SfBottomSheet` hosts the page body in `Content` and the panel in `BottomSheetContent`, so it wraps the content it must cover. API details: Context7 `/syncfusion/maui-toolkit`.

---

## When to Use BottomSheet vs. Shell Navigation Form

| Scenario | Pattern |
|----------|---------|
| Confirm / destructive action (delete, clear) | BottomSheet (stays on same page) |
| Add / Edit form with text input | Shell navigation page with `SafeAreaEdges="All"` + `ScrollView` |

Reason: BottomSheets conflict with the soft keyboard on Android — the keyboard can cover input fields inside the sheet. A dedicated navigation page with `SafeAreaEdges="All"` handles keyboard avoidance natively.

Form page pattern: `crud-form-page.md`; reference page `MyVocaList/UI/Pages/Venues/VenueFormPage.xaml`.

---

## Form Validation Standard

> **This is the single, canonical form-input validation standard for MyVocaList. Every form page
> (Venue, Person/Singer, Songs, Artists, and all future forms) must follow it.** The **Venue form** is the
> single-field reference; the **Person form** (name + birthday + email) is the multi-field reference that
> Songs and Artists copy. Sourced from `Docs/Management/DevCycleCraft/ui-form-validation-guide/`.
>
> Constitutional constraints this standard upholds: Syncfusion-first, native-dialog ban (no
> `DisplayAlert`/summary for validation), MD3 terminology, English-only, and **business logic in Services**
> (validation rules live in `Validate<Field>Input` service methods — never in ViewModels or pages).

### Validation timing — blur first, keystroke on error, submit as safety net

The "Gold Standard" UX rule is **punish late, reward early**. Validation timing is per field and depends on
the field's state:

1. **On blur** (field `Unfocused`): if the field is **dirty** (the user has edited it), run the field's
   service validator and set `HasError`/`ErrorText`. Do **not** fire an error on a *pristine* field the user
   only tabbed through without editing — that is premature and feels aggressive. (Untouched required fields
   are caught by the Save safety net.)
2. **While a field is in error:** re-validate that field **on every keystroke** so the error clears the
   instant it becomes valid ("reward early"). On `TextChanged`, if `<Field>HasError` is currently `true`,
   re-run the validator and clear the error when it passes. Do **not** run full validation on keystroke for a
   field that is *not yet* in error (the "impatient teacher" anti-pattern).
3. **On Save:** re-run **all** field validators (final safety net) plus any cross-field / uniqueness / DB
   checks that require the service (duplicate name, email-taken, confirm-password, inventory). A Save-time
   service failure maps back to the offending field's `HasError`/`ErrorText`.

**Error messages must be specific and actionable** — say what is wrong and how to fix it (e.g. "Name must be
30 characters or fewer"), never a bare "Invalid".

#### Decision table — field type → when it validates

| Field type | Blur (dirty) | Keystroke while in error | Debounced keystroke (~500 ms) | Submit |
|------------|:---:|:---:|:---:|:---:|
| Standard field (name, email, masked date) | ✅ validate | ✅ clear-on-fix | — | ✅ safety net |
| Guidance-only (character counter, strength meter) | — | — | ✅ guidance | — |
| Availability / uniqueness (username, duplicate name) | — | — | ✅ guidance + pending indicator | ✅ authoritative check |
| Cross-field (confirm-password, inventory) | — | — | — | ✅ only |

For any async guidance/availability check, surface a **pending status indicator** while the request is in
flight (visibility of system status) and debounce ~500 ms so the server is not hit per keystroke.

#### Anti-patterns — forbidden as the primary channel

| Anti-pattern | What it is | Why forbidden |
|--------------|-----------|---------------|
| **Wall of Red** | Validating only on Submit, bouncing the user to the top with a list of errors | High cognitive load, form abandonment (R5) |
| **Impatient Teacher** | Validating every keystroke *always* (even before the field is in error) | Penalizes the user mid-entry; aggressive and distracting |
| **Native dialog / summary / snackbar for validation** | `DisplayAlert`, an error-summary banner, or a snackbar to report a field error | Bypasses theme + MD3; not field-addressed; snackbar is for non-blocking success only |

### Wiring the pattern (ViewModel + XAML)

**References:** `VenueFormPage.xaml` + `.xaml.cs` + `MyVocaList/UI/ViewModels/VenueFormViewModel.cs` (single field), `PersonFormPage.xaml` (multi-field).

- **Service (business logic — required):** one `Validate<Field>Input` method per field.
- **ViewModel:** `<Field>HasError` / `<Field>ErrorText` plus a dirty flag; `Validate<Field>Command` skips a pristine field; the property-changed hook re-validates only while the field is already in error. No business rules here.
- **XAML:** `SfTextInputLayout` binds `HasError` / `ErrorText`; the inner input raises the MAUI `Unfocused` event, and the code-behind forwards it to `Validate<Field>Command`.

### Error surfacing — inline only

- Surface every validation error **inline, under the field**, via `SfTextInputLayout`
  `HasError` + `ErrorText`. Never a summary banner, dialog, or snackbar for validation.
- **Field-addressed errors, not substring routing.** Each field has its own `Validate<Field>Input` and its own
  `<Field>HasError`/`<Field>ErrorText`. Do **not** route a single service message to a field by substring
  matching (the Person form's `SetInlineError` substring approach is the pattern to remove, not replicate).

### Masked inputs — dates

- **Masks are mandatory and never persisted.** Separators (`/`) are applied in the UI only; the DB stores a
  date type and the value is re-formatted on display. The user manipulates only the day/month/year numbers.
- **Locale-driven format:** do **not** hard-code a single date format. Localization is currently disabled; see `theme-locale.md § Locale`.
- **Birthday (day/month, no year):** two drop-downs, no year — see `PersonFormPage.xaml`.

### Integer inputs

> **Spec-incomplete — escalated to Helder.** The requirements doc's Integer section ends with
> `<TODO> - complete Integer and append any` (`01-ui-form-validation-guide.md`). Do **not** author integer
> validation rules until Helder completes that section — no rules are invented here. (Traceability item R10.)

---

## Character Counter Pattern

Shown when input is near max length. Reference: `VenueFormPage.xaml` (label with `DataTrigger`s) and `VenueFormViewModel.UpdateCharacterCounter`; the thresholds live in the service (`ShouldShowCharacterCounter`, `GetCharacterCounterInfo`).

---

## Snackbar (non-blocking feedback)

For success/error feedback that doesn't block the user, use `ISnackbarService`:
```csharp
await _snackbarService.ShowSuccessAsync("Venue created");
await _snackbarService.ShowErrorAsync(message);
```

Registered as `AddSingleton<ISnackbarService, SnackbarService>()`.

---

## BottomSheet State Management

The ViewModel owns a `SheetState` (`MyVocaList/UI/ViewModels/SheetState.cs`); XAML binds `SfBottomSheet.State` and `IsOpen` to it through the converters used in `CrudListView.xaml`. A close by drag that must reach the ViewModel is forwarded from `StateChanged` in code-behind.
