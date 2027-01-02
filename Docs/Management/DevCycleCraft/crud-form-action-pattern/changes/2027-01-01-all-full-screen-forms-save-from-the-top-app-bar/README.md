---
id: all-full-screen-forms-save-from-the-top-app-bar
title: All full-screen forms save from the top app bar
status: ✅ Done
target: 2027-01-01
parent: crud-form-action-pattern
goal: Artist, Person, Venue and Event forms have Save in the top app bar and no Save or Cancel in the body.
closed: 2027-01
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

## Result

Pass on the phone (S23 over the USB cable, builds 0.3.0-alpha.0.364 and .371, 2027-01-02): one Save in the top bar on each form, no buttons in the body, saving and the unsaved-changes question work. Needed BUG-105 (`WindowSoftInputModeAdjust="Resize"` in `App.xaml`), so that Back and Save stay visible with the keyboard open.

**Open, minor:**
- The keyboard can hide the lower half of the focused field (Country on Venue, URL on Song, email on Feedback). The text line stays visible.
- Venue: Save from the bottom of the page shows the name error off screen; nothing scrolls to it.
- Character counters are almost black on the dark background.
