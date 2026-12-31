# Task log - F2 Remove proven-unnecessary workarounds

---
## Task: F2 - AutocompleteField and TapToEditField simplification
**Plan:** README.md § Design (this folder)
**Status:** To Review
**Started:** 2026-12-31
**Completed:** 2026-12-31

### Changed files:
- `MyVocaList/UI/Components/TextFields/AutocompleteField.xaml`
- `MyVocaList/UI/Components/TextFields/AutocompleteField.xaml.cs`
- `MyVocaList/UI/Components/TextFields/AutocompleteFieldLogic.cs`
- `MyVocaList/UI/Components/TextFields/TapToEditField.xaml.cs`
- `MyVocaList/UI/Components/TextFields/TapToEditFieldLogic.cs`
- `MyVocaList/Platforms/Android/Resources/values/styles.xml` (new)
- `Tests/Unit/Components/AutocompleteFieldLayoutRulesTests.cs` (new)
- `README.md`, `task-log.md` (this folder), `MyVocaList.sln`

### Component governance
Consumer map and per-consumer risk table: README.md § Consumer map. Approval: given in advance by Helder (2026-12-30).

### Design rows
| Row | Result |
|---|---|
| Off-screen row measuring | Removed; computed height in `AutocompleteFieldLogic` |
| `FindInnerEntry` for read-only and locked | Removed; second `SfTextInputLayout` with a read-only `Entry` |
| `ApplyCaretColor` | Removed; `colorControlActivated` in `styles.xml` |
| 250 ms timer and tree search | Removed; `EditingStarted` / `EditingEnded` events |
| Keyboard hiding | Kept, through the control's own platform view (inner entry no longer used) |

No existing test was changed or removed. No test encoded the 250 ms constant.

### Build notes
Android build: 0 errors. Tests: 2797 passed, 0 failed. New tests were seen failing first (6 of 7 against stubs).

### AC traceability
| AC ID | Criterion | Implementation | Test |
|---|---|---|---|
| REQ-PIC-25 | Entering the text state | `AutocompleteEditingSession`, `TapToEditField` | `AutocompleteFieldLayoutRulesTests.EditingSession_*`; emulator |
| REQ-PIC-26 | Tap releases the pick and edits | `TapToEditField` | existing logic tests; emulator |
| REQ-ACF-30b | Keyboard closes after a pick | `HideSoftKeyboard` | emulator |
| REQ-ACF-11e | Same option can be picked again | unchanged pick handling | emulator |
| none | Menu row height | `DropDownRowHeight` | `DropDownRowHeight_FollowsFontScale` |

### E2E (AVD queue_4gb_api36)
| Check | Result |
|---|---|
| Song: type, pick, tap-to-edit in and out, X, same pick again | Pass |
| Artist: error state, type, pick, keyboard closed | Pass |
| Person: error state, type, pick, blur | Pass |
| Event: type, pick, locked look, X, same pick again, blur without pick | Pass |
| Add singer: type, pick (adds and closes), X, same pick again | Pass |
| Font 1.3: Song rows and pick, Event locked look | Pass |
| Font 1.3: other forms and Add singer | UNVERIFIED |
| Blur without pick and error state on the Add singer sheet | UNVERIFIED (no other focus target, no error seen) |

### Found, not fixed
1. Typing the exact text of the first song option and pressing Enter ends editing but does not run the select command (artist, picture and lyrics stay empty). The keyboard stays open.
2. Add singer sheet, reopened after a pick: `IsLocked` stays true after the sheet resets `Text`, so the field locks after the first typed character. The X recovers it. By code reading the lock rule and reset are the same before F2; not run on the old build.
3. The locked X glyph differs from the editable circle X (as before).
