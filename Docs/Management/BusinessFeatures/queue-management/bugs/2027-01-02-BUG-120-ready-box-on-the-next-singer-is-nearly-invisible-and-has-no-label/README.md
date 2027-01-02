---
id: BUG-120
title: Ready box on the next singer is nearly invisible and has no label
status: ✅ Done
severity: Major
target: 2027-01-02
section: BusinessFeatures
parent: queue-management
goal: The next singer's row shows a clearly visible box labelled Ready, and TalkBack announces it with its state.
closed: 2027-01
kind: bug
---

# Ready box on the next singer is nearly invisible and has no label

The next singer's row shows a clearly visible box labelled Ready, and TalkBack announces it with its state.

## Details

- **Seen on:** S23, debug 0.3.0-alpha.0.371, over the USB cable, 2027-01-02. Finding 3 of the Q2 review (`ux-review.md`).
- **Result:** the unticked box has a contrast of 1.04:1 against the row, the ticked one 1.39:1 (values from the Q2 review); 3:1 is needed. There is no "Ready" text on screen or for TalkBack.
- **Cause:** the `SfCheckBox` in `QueueLivePage.xaml` sets no colours, so the theme defaults land on the `SecondaryContainer` row, and it sets no text or description.
- **Fix:** label it "Ready", use the row's own content colour, and give TalkBack the name and state (REQ-QUEUE-29, unchanged).
