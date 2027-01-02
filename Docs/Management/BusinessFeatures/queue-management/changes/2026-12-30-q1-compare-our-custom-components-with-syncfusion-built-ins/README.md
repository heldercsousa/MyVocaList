---
id: q1-compare-our-custom-components-with-syncfusion-built-ins
title: Q1 Compare our custom components with Syncfusion built-ins
status: 🟡 In Progress
target: 2026-12-30
section: BusinessFeatures
parent: queue-management
goal: Report gain against effort for each custom component that Syncfusion may already offer.
gate: waits for G7; run in a fresh chat
kind: change
---

# Q1 Compare our custom components with Syncfusion built-ins

Rule, source table and findings: `Docs/Management/DevCycleCraft/guidelines-live-sources/README.md`.

**Owns:** a report in this folder
**After:** G7

## Scope

Report only. Start with the floating toolbar (`SfToolbar`, `SfOverlayToolbar`), the queue main button (`SfButton` with icon) and the sheets.

## Done when

One row per component in `MyVocaList/UI/Components/`.

## Result (2027-01-01)

Report: `component-comparison.md`. One component to replace (queue main button), one to delete (`SearchAppBar`), one clean-up (shared sheet code), two to test on a device. The floating toolbar stays. Waits for Helder's review.
## Decisions (Helder, 2027-01-02)

- Approved: queue main button to `SfButton` (T-067 in the feature's `tasks.md`).
- Not chosen, so not started: deleting `SearchAppBar`, the shared sheet base class, the `SfAvatarView` and `SfShimmer` trial.
- Unused `FloatingToolbar` slots: registered as `floatingtoolbar-remove-the-unused-action-slots` under `toolbar-fab-vibrant`, for a fresh session.
