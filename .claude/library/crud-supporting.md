# CRUD Page Design Laws — Confirm-Delete BottomSheet, Shimmer, DI Registration, Empty State

## Confirm-Delete BottomSheet

The confirm sheet lives inside `CrudListView` (`MyVocaList/UI/Components/CrudListView.xaml`), driven by `CrudListViewModelBase`; do not add one to page XAML. Any other destructive action also uses a confirm `SfBottomSheet` (example: `MyVocaList/UI/Components/Sheets/UnsavedChangesSheet.xaml`). Rules: `dialogs-validation.md`.

## Shimmer Skeleton

Internal to `CrudListView` (`MyVocaList/UI/Components/Lists/CrudList/CrudListSkeleton.xaml`, its `IsActive` bound to `IsInitialLoading`); add no skeleton to list page XAML. Bones match the `ListItem` height. Trap: it uses stock `Border` bones because `SfShimmer` `CustomView` renders white.

## DI Registration

`code-style-reference.md § DI Registration Conventions`.

## Empty State

Use the `EmptyState` component (`MyVocaList/UI/Components/States/EmptyState.xaml`) for all empty and no-results states; `CrudListView.xaml` shows both: `IsEmptyNoItems` (no records) and `IsEmptyNoResults` (search matched nothing).
