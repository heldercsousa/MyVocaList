# queue-management - Findings

## T-002 Toolkit control findings

Package: `Syncfusion.Maui.Toolkit` 1.0.12 (`Directory.Packages.props`). Context7 `/syncfusion/maui-toolkit` has no 1.0.12 index and served v1.0.112; its README control list confirms Expander, Segmented Control, Bottom Sheet and Accordion, and has no Snackbar. Exact type names were taken from the shipped package XML docs (`lib/net10.0-android36.0/Syncfusion.Maui.Toolkit.xml`). XAML namespace: `xmlns:toolkit="http://schemas.syncfusion.com/maui/toolkit"`.

| Need | REQ | Available | Type | Namespace | Source |
|------|-----|-----------|------|-----------|--------|
| Snackbar | REQ-QUEUE-47 | NO (not in the Toolkit control list; no type in the 1.0.12 package XML) | - | - | Context7 README control list; package XML grep |
| Expander | REQ-QUEUE-13/14 | YES | `SfExpander` | `Syncfusion.Maui.Toolkit.Expander` | Context7 README (Expander); package XML |
| Segmented control | REQ-QUEUE-13/14 | YES | `SfSegmentedControl` | `Syncfusion.Maui.Toolkit.SegmentedControl` | Context7 README (Segmented Control); package XML |
| Bottom sheet | - | YES | `SfBottomSheet` | `Syncfusion.Maui.Toolkit.BottomSheet` | Context7 README (Bottom Sheet); package XML |
| Accordion (alt.) | - | YES | `SfAccordion` | `Syncfusion.Maui.Toolkit.Accordion` | package XML |

Verdicts:
- REQ-QUEUE-47: no Toolkit snackbar. The snackbar replaces the inline feedback line only if one exists, so the inline line stays; do not add a custom snackbar.
- REQ-QUEUE-13/14: use the Toolkit `SfExpander` (no need for the `SfListView` group fallback).
- Caveat: only type existence was verified, not behavior. Context7 had no member-level docs for these controls at this version.

## T-001 drag-reorder spike

**Verdict: UNVERIFIED** (docs only; the spike page was not built or run on the emulator, so there is no PASS). Syncfusion.Maui.ListView resolves to the suite version in `Directory.Packages.props` (35.2.12). Docs were read via `sf-maui-mcp` because Context7 only indexes the Toolkit.

### API (from Syncfusion docs)
- `SfListView.DragStartMode`: `None` (default) | `OnHold` | `OnDragIndicator` (flags, combinable). `OnHold` is the Android long-press path.
- `DragIndicatorView` (needs `ListView="{x:Reference list}"`) for a drag-handle variant.
- `ItemDragging` event, `ItemDraggingEventArgs`: `Action` (`DragAction.Start` / `Dragging` / `Drop`), `NewIndex`, `OldIndex`, `Bounds`, `Cancel`. Namespace `Syncfusion.Maui.ListView` (`GetVisualContainer()` is in `.Helpers`).
- Per-row refusal: docs show `if (e.Action == DragAction.Start && e.NewIndex == 3) e.Cancel = true;`. A pinned or non-Waiting row would be refused the same way by checking the item at that index.
- `DragDropController.UpdateSource = true` writes the reorder to the bound collection. Without it the reorder only changes the view and is lost on sort, group or refresh.

### Documented limits
- `GridLayout` does not support drag-drop (use `LinearLayout`).
- Groups, header and footer cannot be reordered; auto-scroll while dragging is supported.

### Not verified (need an emulator run before PASS)
Drop callback old/new index values, pinned-row refusal, scrolling coexisting with long-press. T-045c and T-047a stay blocked on this until verified. REQ-QUEUE-32 is expected to apply if it passes, otherwise 32a..32c.

### T-001 emulator attempt (2026-12-19) — still UNVERIFIED

- The emulator and adb worked (AVD booted in under 90 s, device `emulator-5554`, boot complete). The attempt stopped at the Android build: `-t:Install` produced no APK (the old app stayed installed) and `-t:Run` hung over 3 minutes with an MSBuild node crash (`MSB4166`). No drag behaviour was tested. Verdict stays UNVERIFIED.
- Next try: delete `MyVocaList/obj/Debug/net10.0-android` and `bin/Debug/net10.0-android`, then deploy from Visual Studio or a shell without the 3-minute cap.
- Compile-time facts found: `ItemDraggingEventArgs` has no `ItemData` property (read the dragged row from the bound collection with `OldIndex`); `DragStartMode` and `ItemDragging` live in the `Syncfusion.Maui.ListView` namespace (no `.DragDrop` sub-namespace).

### T-001 emulator run (2026-12-20) — PARTIAL PASS (reorder works; two points still unverified)

**Verdict: PASS for long-press drag reorder with `SfListView` (`DragStartMode=OnHold`, `LinearLayout`).** Seen on the Android emulator (`pixel_5_-_api_36_0_1`, API 36) with a throwaway page (12 string rows, `ItemSize=70`, `DragDropController.UpdateSource=true`, `ItemDragging` handler writing a log label). The spike code was reverted and is not committed.

Evidence:
- A plain `adb shell input swipe` (even 3 s long) only scrolled the list: touch slop fires before the long-press. It does not work as a drag driver.
- `adb shell input draganddrop 500 830 500 270 3000` (hold, then move) on "Row 5" (index 4) dragged it to the top. Screenshot after: Row 5, Row 1, Row 2, Row 3, Row 4, Row 6 ... The `Drop` callback fired with `OldIndex=4`, `NewIndex=0`. Indexes are zero-based positions in the bound collection.
- Long-press drag and normal scrolling coexist: the swipe scrolled the list, the held drag reordered it.

Still UNVERIFIED (the run was limited to one build; a rebuild takes about 6 minutes):
- Whether the bound `ObservableCollection` itself was reordered. The log read the collection inside the `Drop` callback and still showed the old order (1,2,3,4,5), so `UpdateSource` is probably applied after the event. The view did reorder. Read the collection after the event (for example after a dispatch) or use the `OldIndex`/`NewIndex` pair from the event to call the service; do not rely on the collection order inside the callback.
- Pinned-row refusal (`e.Cancel = true` on `DragAction.Start`): code was in the spike but that gesture was not driven.

Consequence for the feature: REQ-QUEUE-32 can be treated as applicable (drag reorder works), with the service call driven from `OldIndex`/`NewIndex` on `Drop`. T-045c / T-047a should still check the refusal and the post-drop collection state on the emulator. Tooling notes: a cold Android build in a fresh worktree took 6m08s; `adb install -r` of `com.myvocalist-Signed.apk` and `monkey -p com.myvocalist` launch worked; the emulator booted in under 2 minutes.
