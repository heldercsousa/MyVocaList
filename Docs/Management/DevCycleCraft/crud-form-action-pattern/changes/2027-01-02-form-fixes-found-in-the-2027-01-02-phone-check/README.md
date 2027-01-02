---
id: form-fixes-found-in-the-2027-01-02-phone-check
title: Form fixes found in the 2027-01-02 phone check
status: 💡 Pending
target: 2027-01-02
parent: crud-form-action-pattern
goal: On every form the focused field is fully visible, counters are readable and correct, and a failed Save shows its errors.
kind: change
---

# Form fixes found in the 2027-01-02 phone check

Source: phone check on the S23, builds 0.3.0-alpha.0.364 and .371, screen reader off (`Docs/DevEnv/device-debug-log.md`). Nothing is fixed yet.

## Problems

1. The keyboard hides the lower part of the focused field: Country on Venue, YouTube URL and artist on Song, email on Feedback. The text line stays visible.
2. Character counters are almost black on the dark background. On one form the counter stayed at "0/60" after typing.
3. Venue: Save from the bottom of the page shows the name error off screen, and nothing scrolls to it.
4. Event: with name and mode both empty, the first Save shows only "Select a mode"; "Name is required" appears on a later Save.
5. Event: "Mechanical Karaoke" is cut to "Mechanical ..".
6. Event: Back after a change asks nothing; Venue, Person and Artist ask before discarding.
7. Person: the Full Name label looks smaller than the others, and the birth dropdowns are taller than the text fields.

## Before the fix

Find the cause of each one first. Items 2 and 7 may sit in a shared component: then the four gates apply and the change gets its own item.
