# Design — unsaved-changes guard on navigation

## Approach
Guard the user's leave gestures, not all navigation. Save, replace and sub-page calls then need no bypass flags. `Shell.OnNavigating` was rejected: it cannot tell those apart from a user leaving.

## Parts
- `Domain/ServicesInterfaces/IUnsavedChangesForm`: `bool HasUnsavedChanges`, `Task<bool> ConfirmLeaveAsync()` (true = leave). `ISharedLinkForm` extends it.
- Each form ViewModel takes a snapshot of its editable values after loading and compares against it.
- `UI/Components/Sheets/UnsavedChangesSheet`: a new `SfBottomSheet` wrapper with bindable title, message and button texts, extracted from the song page's inline sheet. It becomes governed once a second page uses it (add it to `component-safety-gate.md`).
- Each page sends `OnBackButtonPressed` (after its existing checks) and `Shell.BackButtonBehavior` to the same method: ask if changed, then `..`. Cancel commands use it too.
- Flyout Exit (`AppShellViewModel`): look for a changed form in the navigation stack; bring it to the top and ask before popping to root. With several changed forms stacked, each is asked, topmost first, stopping at the first "Keep editing".
- Pages close the soft keyboard before the question opens (a page-side helper, so the governed sheet is not changed).

## Tests
ViewModel tests per form for clean, changed, reverted, app-filled and confirm outcomes. Page wiring is checked on the emulator.
