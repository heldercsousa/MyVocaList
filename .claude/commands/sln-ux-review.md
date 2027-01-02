# UX Review Command (`/sln-ux-review`)

Review real screens of the app from device screenshots and rank what to improve. Report only: it changes no code.

**Invocation:** `/sln-ux-review <screen or flow> [--flow "<user goal>"]`, for example `/sln-ux-review Queue live --flow "finish a singer and start the next"`.

## 1. Capture

1. Device: `adb devices`. Prefer the phone; use the emulator only if no phone is connected. No device → stop and say so. Never review from XAML alone.
2. Use invented data only (no real singers, venues or events in a screenshot that is kept).
3. One capture per state that matters: filled, empty, loading, error, selection, open sheet, long text. Use the session scratchpad:
   - `adb exec-out screencap -p > <scratchpad>/<screen>-<state>.png`
   - `adb exec-out uiautomator dump /dev/tty` for sizes and labels. It cannot dump while a timer ticks; pause the event first.
4. Look at every capture before judging it.

## 2. Review

Context for every step: a host runs the queue on a phone at a loud, dim event, one hand free, little time.

1. **Goal walk-through:** count the taps for the user goal, and note where the user must stop, read or guess.
2. **`design-critique`** skill on the captures.
3. **`accessibility-review`** skill, with these overrides: touch targets are at least **48×48 dp** (not 44 px); keyboard and ARIA items do not apply to a phone app; check TalkBack labels instead. Measure contrast from the token values in `DESIGN.md`.
4. **`ux-copy`** skill on titles, buttons, empty states and messages.
5. **MD3 check** of each component on the screen, with a quote and URL (`workflow.md` Rule 6). Static values only; Expressive motion is out of scope.
6. **Syncfusion check:** for anything hand-built, name the built-in that could replace it, or say that none was found.

## 3. Report

Save as `ux-review.md` in the item folder, or in a new `changes/` item. Keep the captures only if they are needed as evidence.

| # | Screen and state | Problem and its effect on the host | Evidence | Severity | Effort | Suggested change |
|---|---|---|---|---|---|---|

- **Severity:** Critical (blocks or misleads during an event) · Major (slows every use) · Minor (polish). Sort by severity, then by effort.
- Separate what was **seen** on the device from what is **assumed**. List what a screenshot cannot show (motion, sound, TalkBack order).
- Add what works well, so that it is not redesigned away.
- End with the three changes worth doing first.

## 4. Redesign (only when asked)

- Offer **three directions that differ in structure**, not in colour, each with its trade-off. Helder picks one.
- Tools: Stitch MCP with `DESIGN.md` uploaded and invented data, or local HTML mockups captured with `playwright-cli`. Both are visual references. Stitch keeps our layout requests but not our values: it rebuilt the palette from `primary` and changed the font (test of 2027-01-01), so never copy its colours or type. The screen is then built from Syncfusion controls, our styles and a spec.
- `DESIGN.md` is generated: refresh it with `python .claude/scripts/design_md.py`.
