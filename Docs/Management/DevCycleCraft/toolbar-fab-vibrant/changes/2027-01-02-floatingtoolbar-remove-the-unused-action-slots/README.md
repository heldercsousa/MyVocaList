---
id: floatingtoolbar-remove-the-unused-action-slots
title: "FloatingToolbar: remove the unused action slots"
status: 💡 Pending
target: 2027-01-02
section: DevCycleCraft
parent: toolbar-fab-vibrant
goal: Remove slots 3, 4 and 5 of FloatingToolbar, which no screen uses, with no visible change on the five list pages.
gate: "Governed component: Helder approves the consumer map and risks before any edit; run in a fresh session."
kind: change
---

# FloatingToolbar: remove the unused action slots

Helder, 2027-01-02: record this and do it in a fresh session. It is **not** an approval of the change: get that after the consumer map and the risks below are rechecked (`component-change-governance.md`, gate 4).

## What and why

`FloatingToolbar` has five action slots and only two are used. The other three are dead code in a shared component. Keep the component itself: the Q1 comparison (`component-comparison.md` in the queue-management Q1 change) decided against `SfToolbar`.

- **Remove:** slots 3, 4 and 5. Per slot: `ActionNIcon`, `ActionNCommand`, `ActionNDescription`, `ActionNIsSelected`, the computed `HasActionN`, and `actionNButton` in the XAML.
- **Keep:** slots 1 and 2 as they are, including `Action2IsSelected`, so that both slots stay alike.
- **Correct:** comments that say "up to 5" actions.
- **Do not touch:** `Action1..3` in `UI/Components/AppBars/`. They belong to another component.

## Consumer map (source survey, 2027-01-02)

The only direct consumer is `UI/Components/CrudListView.xaml`: slot 1 is Select all, slot 2 is Delete. It brings the toolbar to five pages, and none of them sets a slot.

| Consumer | What could break | Verification |
|---|---|---|
| Venues, People, Artists, Songs, Queue (events) | Toolbar width or padding changes when the hidden buttons go | Same screenshot before and after, in selection mode |
| Same | Select all or Delete stops working | Select one, select all, clear, delete one |

## Acceptance criteria

- **AC-1:** No `Action3`, `Action4` or `Action5` member is left in `FloatingToolbar`, and nothing in the solution refers to one.
- **AC-2:** The toolbar looks and works the same on the five pages.
- **AC-3:** Android build with 0 errors; all tests pass.

## Steps

1. Repeat the consumer search, with a tool that does not shorten its output (`rtk` does).
2. Check the two-action toolbar against the MD3 toolbar specs.
3. Bring the map and the risks to Helder for approval.
4. Edit in a worktree, build, test, check the five pages on a device.
5. Task-log entry with the consumer map and the risk table.

**Files owned:** `UI/Components/Toolbars/FloatingToolbar.xaml`, `FloatingToolbar.xaml.cs`
