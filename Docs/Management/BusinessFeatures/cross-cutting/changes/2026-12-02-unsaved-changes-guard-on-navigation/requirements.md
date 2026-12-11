# Requirements — unsaved-changes guard on navigation

Written 2026-12-11 under Helder's goal "when no decision exist yet, do it". Choices marked *(assumed)* are open to change.

Forms: Song, Artist, Venue, Person.

| ID | Criterion |
|----|-----------|
| REQ-GUARD-01 | A form has unsaved changes when a value the user can edit (picture included) differs from what was loaded. On a new form, any entered value, chosen picture or pending video link counts. |
| REQ-GUARD-02 | Reverting an edit to the loaded value leaves the form clean. *(assumed)* |
| REQ-GUARD-03 | Values the app fills by itself while opening or looking things up (stored data, a looked-up artist photo, a description) do not count as changes. |
| REQ-GUARD-04 | Top-bar back, Android Back and Cancel on a changed form show a bottom sheet: "Discard changes?" with "Keep editing" and "Discard". The on-screen keyboard closes first, so both buttons are visible. Open sheets and drop-downs still close first on Back. |
| REQ-GUARD-05 | "Keep editing" (also Back or dismissing the sheet) stays on the form with every value intact. "Discard" leaves the form. |
| REQ-GUARD-06 | A clean form is left at once, with no sheet. |
| REQ-GUARD-07 | Save, and the app's own navigation (video player, video search, map picker, replacing the form after a save or a duplicate pick), never show the sheet. |
| REQ-GUARD-08 | Flyout Exit with a changed form open asks first; "Keep editing" stays on that form. |
| REQ-GUARD-09 | The existing shared-link question on the song form keeps its wording and behaviour, and now uses the same definition of unsaved changes. |

Flyout destinations other than Exit open on top of the form and discard nothing, so they do not ask. *(assumed)*
