---
id: floating-toolbar-uses-the-md3-vibrant-colour-roles
title: Floating toolbar uses the MD3 vibrant colour roles
status: ✅ Done
target: 2027-01-01
parent: toolbar-fab-vibrant
goal: Vibrant toolbar uses primary container and on primary container, with a readable pressed state.
closed: 2027-01
kind: change
---

# Floating toolbar uses the MD3 vibrant colour roles

Helder, 2027-01-01: "About the decisions, always follow MD3 recommended patterns." This is the approval for this governed-component change.

## MD3 evidence

Vibrant scheme, m3.material.io/components/toolbars/specs: container `Primary container`; standard button `On primary container`; toggle tonal button `Surface container` / `On surface`. Our toolbar used `SecondaryContainer` / `OnSecondaryContainer`, a choice made for the former indigo theme.

Contrast with the current palette: icon on container 4.53:1 (3:1 needed for icons); selected button on container 5.16:1. The old pressed background would leave a dark icon at 1.17:1, so the pressed state changes too.

## Acceptance criteria

- **AC-1:** Container `PrimaryContainer`; unselected icons `OnPrimaryContainer`.
- **AC-2:** Selected button stays `SurfaceContainer` with an `OnSurface` icon.
- **AC-3:** A pressed button shows the platform's own press feedback (ripple on Android), and no colour is left after release. The icon stays readable. *Changed 2027-01-02:* the hand-made state layer stayed visible after release on the phone, and Android already draws a ripple, so the press handlers go.
- **AC-4:** Sizes, slots, commands and TalkBack labels do not change.
- **AC-5:** The comments in both files describe the real colours and layout.

## Consumers and risk

Consumers: Venues, People, Artists, Songs and Queue (events) list pages, all through `CrudListView`.

| Consumer | What could break | Verification |
|---|---|---|
| Venues, People, Artists, Songs, Queue | The toolbar competes with the FAB beside it, or an icon is hard to read | Screenshot in selection mode on each page |
| Same | A button keeps the pressed colour after release | Press and release; select all, then clear |

**Files owned:** `UI/Components/Toolbars/FloatingToolbar.xaml`, `FloatingToolbar.xaml.cs`

## Result

Pass on the phone (S23 over the USB cable, builds 0.3.0-alpha.0.364 and .371, 2027-01-02): MD3 colours on all five lists, readable icons, ripple while pressed, no circle left afterwards.

**Note:** the hot-pink toolbar now draws more attention than the pale-pink FAB beside it. MD3 offers the standard (neutral) scheme as the calmer option.
