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
