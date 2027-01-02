---
id: BUG-115
title: Typing an option's exact text and pressing Enter skips the pick
status: 💡 Pending
severity: Major
target: 2026-12-31
section: DevCycleCraft
parent: autocomplete-component
goal: Pressing Enter on text that equals an option behaves like picking it, or clearly does not pick. Today the song title is accepted but artist, picture and lyrics stay empty.
kind: bug
---

# Typing an option's exact text and pressing Enter skips the pick

Pressing Enter on text that equals an option behaves like picking it, or clearly does not pick. Today the song title is accepted but artist, picture and lyrics stay empty.

## Details

- **Seen on:** new Song form, emulator, build with F2 (2026-12-31).
- **Steps:** type the exact text of the first option ("Yesterday") and press Enter.
- **Confirmed on the phone** (S23, build 0.3.0-alpha.0.364, 2027-01-02, with "Bohemian Rhapsody").
- **Also seen there:** after X and a new title, the artist of the previous pick stays.
- **Result:** editing ends and the title shows, but `SelectCommand` does not run and the keyboard stays open.
- **Cause (from the F1 spike):** the control selects the exact match on Enter without raising `SelectionChanging`, where the field handles a pick.
- **Not known:** whether this happened before F2. The severity is a proposal.
- **Fix needs** a regression test that fails first (`bug-tracking.md`).
