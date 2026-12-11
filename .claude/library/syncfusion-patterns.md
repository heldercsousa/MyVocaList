# Syncfusion — project decisions and gotchas

API details are not kept here. Look them up:
- Toolkit controls: Context7 `/syncfusion/maui-toolkit` (version from `Directory.Packages.props`).
- Community-License suite (Inputs, Buttons): `sf-maui-mcp`; results can be noisy, so check them against the package version.

## Styles must exist before use

Before `Style="{StaticResource Key}"`, find the key in `MyVocaList/Resources/Styles/` (`MaterialStyles.xaml`, `MaterialColors.xaml`). A missing key crashes the page at runtime. Add a missing style in the same commit that references it.

Use `BoxView.Color` (not `BackgroundColor`) for fills, including the `Divider` style.

## ContentView BindableProperty wiring

- Value maps 1:1 to one XAML property: bind in XAML with `Source={x:Reference self}`.
- Any derived logic (visibility, alignment, several elements): set the elements in a `propertyChanged` callback.
- Pick one of the two per property, never both.

## Compiled bindings from inside a DataTemplate

`BindingContext.X` through `x:Reference page` is typed `object`, so the binding never updates after the first load. Expose a typed property on the page (`public MyViewModel ViewModel => _viewModel;`) and bind `ViewModel.X`. Example: `UI/Pages/People/PeoplePage.xaml.cs`.

## Forms

- Validate on blur: handle the editor's `Unfocused` event and call the ViewModel `Validate<Field>Command`. Example: `UI/Pages/Venues/VenueFormPage.xaml`. Timing rules: `dialogs-validation.md § Form Validation Standard`.
- Birthday is day and month only, no year, entered with two dropdowns. Example: `UI/Pages/People/PersonFormPage.xaml`.

## Bottom sheets

`SfBottomSheet` only. Example: `UI/Components/Sheets/UnsavedChangesSheet.xaml`.

## Terminology

MD3 separates **monogram** (initials in a circle, `ListItemLeadingMonogram`) from **avatar** (photo; not implemented).
