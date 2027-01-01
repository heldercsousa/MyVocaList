---
id: all-full-screen-forms-save-from-the-top-app-bar
title: All full-screen forms save from the top app bar
status: 🟡 In Progress
target: 2027-01-01
parent: crud-form-action-pattern
goal: Artist, Person, Venue and Event forms have Save in the top app bar and no Save or Cancel in the body.
kind: change
---

# All full-screen forms save from the top app bar

Helder, 2027-01-01: "About the decisions, always follow MD3 recommended patterns." This settles the open question from 2026-07-12: the Artist, Person and Venue forms stay full screen and follow the Song form. `crud-form-page.md` already forbids a bottom sheet for a form with keyboard input.

## MD3 evidence

- "To save a selection in a full-screen dialog, use Save. The close icon or dismissive action, such as Cancel or Back, should close the dialog." (m3.material.io/components/dialogs/guidelines)
- "The primary action should alter or exit the entire page, like Send, Save, or Edit." (m3.material.io/components/app-bars/guidelines)

## Acceptance criteria

- **AC-1:** The Artist, Person, Venue and Event forms have one `Save` `ToolbarItem` bound to `SaveCommand`.
- **AC-2:** None of them has a Save or Cancel button in the page body. Buttons inside bottom sheets do not change.
- **AC-3:** Save does what the old button did. Back leaves the form, and the unsaved-changes question still appears where it exists today.
- **AC-4:** `CancelCommand` stays where code-behind or tests use it.

Level C (XAML only): no mandatory automated test; checked on the phone.

**Example:** `UI/Pages/Songs/SongFormPage.xaml`.
**Files owned:** `ArtistFormPage.xaml`, `PersonFormPage.xaml`, `VenueFormPage.xaml`, `EventFormPage.xaml`
