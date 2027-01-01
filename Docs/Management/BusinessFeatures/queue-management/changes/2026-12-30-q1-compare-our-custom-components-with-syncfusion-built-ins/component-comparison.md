# Custom components compared with Syncfusion built-ins

Date: 2027-01-01. Report only: no code was changed, and every change below needs Helder's approval (Syncfusion gate; governed components also need their four gates).

## Result

Most of our components already wrap a Syncfusion control, or are layout that Syncfusion does not offer. Only one should be replaced.

| Verdict | Components |
|---|---|
| **Replace** | Queue main button → Toolkit `SfButton` |
| **Delete** | `SearchAppBar` (no consumers) |
| **Simplify our own code** | The five sheets that repeat the same open/close code |
| **Test before deciding** | `ListItemLeadingMonogram` and `ListItemLeadingAvatar` → `SfAvatarView`; the list skeleton → `SfShimmer` |
| **Keep** | Everything else, including `FloatingToolbar` |

## The three priority cases

### 1. Floating toolbar: keep ours

`SfToolbar` and `SfOverlayToolbar` are real, so our old guideline was wrong to say that Syncfusion has none. They still do not pay off here.

- **Package:** they need `Syncfusion.Maui.Toolbar` 35.2.12, which we do not reference. The types with the same names inside `Syncfusion.Maui.Core` are internal. Its dependencies (Core, Popup) are already restored on this machine.
- **What it offers:** an item model, overflow modes, single and multiple selection, tooltips, corner radius, disabled colours, vertical layout.
- **What we use:** one host (`CrudListView`) with two buttons, Select all and Delete. None of overflow, separators or vertical layout is needed.
- **Gain:** about 400 lines of ours (`FloatingToolbar.xaml` and `.xaml.cs`) would go.
- **Effort and risk:** medium. A new package, and a governed host that five list pages use. Colours, the pill shape and TalkBack labels must be proved again. The package XML shows that it publishes accessibility nodes, but not whether an icon-only item can carry its own label.
- **`SfOverlayToolbar`** is a second toolbar that opens over the first, with a back icon. It is not an MD3 floating toolbar.
- **Cheaper improvement:** our class repeats one block for five slots, and two are used. Removing the three unused slots gives much of the gain with no new package.
- **Look again if** a screen needs more actions than fit, or overflow.

### 2. Queue main button: replace with `SfButton`

- **Today:** a `Border` with a tap gesture, 56 dp high, with hand-written disabled dimming and no pressed state.
- **Built-in:** Toolkit `SfButton` (already referenced and used in our cards and sheets) has icon, text, `Command`, `CornerRadius`, ripple and disabled state.
- **Gain:** touch feedback on the most used control of the night, and a real button for TalkBack. Less markup.
- **Effort:** small. One page, not a governed component.
- **Known trap:** `SfButton` cannot tint an `ImageSource` (noted in `Menu.xaml.cs`). Use an icon file that already has the right colour, or a `Content` template as `Menu` does.
- **Do it together with** an icon that changes with the label (Q2).

### 3. Sheets: already built-in; remove our repetition

All eight sheets use the Toolkit `SfBottomSheet`. Nothing to replace.

- **Repetition:** `AddSingerSheet`, `SongPickerSheet`, `ReadyCheckSheet`, `EndEventConfirmSheet` and `UnsavedChangesSheet` each contain the same guard, `SyncState` and `OnSheetStateChanged` code for BUG-023.
- **Why it matters:** the copies have drifted. After a drag or a tap outside, four of them run the cancel command and close again inside the guard; `EndEventConfirmSheet` only runs the command. No failure was seen; it is a risk.
- **Suggestion:** one small base class with the guard and the open/close logic. Each sheet keeps its own commands.
- **Effort:** medium. `UnsavedChangesSheet` is governed (four form pages), so it needs its own task. The four queue sheets can go first.
- `SfBottomSheet` offers `StateChanged` but no cancellable "closing" event, so the guard itself is still needed.

## Every component

Lines = XAML + C#. Effort: S under half a day, M about a day, L several days (rough guesses, not measured).

| Component | Lines | Already uses | Possible built-in | Gain | Effort | Verdict |
|---|---:|---|---|---|---|---|
| `AppBarBase` | 92 | – | None found | – | – | Keep |
| `SmallAppBar` | 151 | Stock | None found. `SfToolbar` has no title, subtitle or Shell title support | – | – | Keep. All trailing actions are announced as "Action": fix the labels in a governed task |
| `SearchAppBar` | 151 | `SearchInputField` | – | 151 lines less | S | **Delete**: only its own files and one comment mention it |
| `SearchBar` | 110 | `SearchInputField` | `SfTextInputLayout` | – | – | Keep. Our note says it fails for this borderless pill |
| `CrudListView` | 747 | `SfListView`, `SfPullToRefresh`, `SfBottomSheet` | `SfShimmer` for the hand-made skeleton | Standard shimmer | S to test | Keep. **Test** `SfShimmer` again on the pinned version; our note says its custom view rendered white |
| `CurrentSingerCard` | 132 | `SfButton` | `SfCardView` | Only the border | S | Keep. The content is ours either way |
| `ListItem` | 195 | – | None found. `SfListView` leaves the row template to us | – | – | Keep |
| `ListItemCheckbox` | 62 | `SfButton`, `SfCheckBox` | – | – | – | Keep |
| `ListItemLeadingAvatar` | 68 | Stock | `SfAvatarView` (Core, referenced) | About 60 lines | S | **Test**: ours keeps an icon visible when the image fails to load |
| `ListItemLeadingMonogram` | 70 | Stock | `SfAvatarView` with initials | About 70 lines | S | **Test** together with the avatar |
| `ListItemLeadingImage` | 88 | Stock | `SfAvatarView`, square | Small | S | Keep unless the avatar test passes |
| `ListItemOverflowButton` | 27 | `OverflowMenuButton` | – | – | – | Keep (thin wrapper) |
| `EmptyState` | 94 | Stock | `SfListView.EmptyView` only hosts a view | – | – | Keep |
| `ImagePickerField` | 341 | Stock | None found | – | – | Keep |
| `Menu` | 408 | `SfPopup`, `SfButton` | None found for a menu in our packages | – | – | Keep (includes the four helper files) |
| `OverflowMenuButton` | 162 | Stock `ImageButton` | `SfButton` with icon | None: the tint limit | S | Keep |
| `AutocompleteField` | 1,107 | `SfAutocomplete`, `SfTextInputLayout` | – | – | – | Keep. F2 has just removed the workarounds that proved unnecessary |
| `SearchInputField` | 126 | Stock `Entry` | None found for a borderless input | – | – | Keep. F3 has just reduced it |
| `TapToEditField` | 440 | Hosts an editor | None found | – | – | Keep |
| `SnackbarComponent` | 65 | CommunityToolkit Snackbar | None in the Toolkit (finding T-002) | – | – | Keep. See the note below |
| `FloatingToolbar` | 396 | Stock | `SfToolbar` (new package) | About 400 lines | M | Keep; drop the unused slots |
| `AddSingerSheet` | 230 | `SfBottomSheet` | – | – | M, shared | Keep; use the base class |
| `SongPickerSheet` | 172 | `SfBottomSheet` | `SfListView` for its `CollectionView` | Same list control everywhere | S | Keep; use the base class |
| `ReadyCheckSheet` | 143 | `SfBottomSheet` | – | – | M, shared | Keep; use the base class |
| `EndEventConfirmSheet` | 126 | `SfBottomSheet` | – | – | M, shared | Keep; use the base class |
| `UnsavedChangesSheet` | 198 | `SfBottomSheet` | – | – | M, shared | Keep; base class in its own governed task (`LeaveQuestion` included) |
| `UpdateAvailableBottomSheet` | 92 | `SfBottomSheet` | – | – | – | Keep |
| `UpdateRequiredBottomSheet` | 81 | `SfBottomSheet` | – | – | – | Keep |
| `WhatsNewBottomSheet` | 126 | `SfBottomSheet` | – | – | – | Keep |
| *Queue main button* (page) | ~30 | `Border` | Toolkit `SfButton` | Press feedback, real button | S | **Replace** |
| *Queue bottom bar* (page) | ~20 | `Grid` | `SfToolbar` (new package) | Little: two icon buttons | M | Keep for now; Q3 decides the layout |

**Snackbar note:** REQ-QUEUE-47 kept inline text on the live screen because the Syncfusion Toolkit has no snackbar. The app already has one, with an undo action, used by ten ViewModels. Q3 should consider it for queue messages and Undo.

**Bottom bar note:** MD3 says: "The **bottom app bar** is no longer recommended and should be replaced with the **docked toolbar**" (https://m3.material.io/components/toolbars/overview). This is a layout decision for Q3 and does not require `SfToolbar`.

## Suggested order

1. Queue main button → `SfButton`, with the matching icon.
2. Delete `SearchAppBar`.
3. Sheet base class, queue sheets first.
4. One short spike: `SfAvatarView` and `SfShimmer` on a device.

## Sources and limits

- Component facts: source survey with `git grep`; consumer counts of `SearchAppBar`, `FloatingToolbar`, `SnackbarComponent` and the sheet guard confirmed with a second script.
- Syncfusion facts: XML docs and public types of the packages at our pinned versions (Toolkit 1.0.12, suite 35.2.12), plus the `Syncfusion.Maui.Toolbar` 35.2.12 package read without installing it. Context7 supplied the `SfBottomSheet` list, from a newer Toolkit version, checked against the 1.0.12 docs.
- `sf-maui-mcp` answers again (no 403), but its toolbar searches returned only release notes and install pages.
- "None found" means not in the packages we reference; the rest of the Syncfusion suite was not searched, except the toolbar.
- Nothing was built or run with a replacement control. Every gain is expected, not measured.
- `AutocompleteField`, `TapToEditField` and `ImagePickerField` were surveyed in part, not read in full.
