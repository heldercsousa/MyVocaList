# CRUD Page Design Laws

> The laws and decision guidance for list/form page pairs. Not a copy-paste template.
> Living reference: `MyVocaList/UI/Pages/Venues/` and `MyVocaList/UI/ViewModels/VenuesViewModel.cs`.

## The Three Laws (non-negotiable)

**1. MD3 compliance always.** Every layout decision is traceable to the Material Design 3 specification. No custom pattern that contradicts MD3, not even for convenience or "it looks fine". In doubt, check the spec first.

**2. Use existing custom components when the slot fits.** `SmallAppBar`, `SearchBar`, `ListItem` (with `ListItemLeadingAvatar` / `ListItemLeadingImage` / `ListItemLeadingMonogram`, `ListItemCheckbox`, `ListItemOverflowButton`), `FloatingToolbar`, `EmptyState`. Build a new component only when none covers the need.

**3. Syncfusion first. Custom second.** Check the Toolkit, then the Community-License suite, before a stock MAUI control or a custom component. A Syncfusion control covering 90% of the need beats a custom one. No new DevExpress usage.

## Section files

Read ONLY the file(s) your task needs.

| Section file | Covers |
|---|---|
| `crud-listview.md` | `CrudListView` and `CrudListPageBase` |
| `crud-migration-specfirst.md` | Page migration checklist, spec-first for CRUD |
| `crud-appbar-list-toolbar.md` | App bar, list layout, gestures, FloatingToolbar |
| `crud-form-page.md` | Form page laws |
| `crud-checklists.md` | ViewModel and code-behind checklists (list page) |
| `crud-supporting.md` | Confirm-delete sheet, shimmer, DI, empty state |
