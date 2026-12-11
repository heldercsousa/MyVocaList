# Picker Pages — return a value through a message

A full page that lets the user choose something and hands it back to the page that opened it. Inline suggestions use `AutocompleteField` instead (`ux-patterns.md § Autocomplete`).

| Piece | Reference |
|---|---|
| Message record | `MyVocaList/UI/Messages/VenuePlacePickedMessage.cs`, `YouTubeVideoPickedMessage.cs` |
| Picker page + ViewModel (sends) | `UI/Pages/Venues/VenueMapPickerPage.xaml`, `UI/ViewModels/VenueMapPickerViewModel.cs`; `UI/Pages/Songs/YouTubeSearchPage.xaml`, `UI/ViewModels/YouTubeSearchViewModel.cs` |
| Caller (receives) | `UI/ViewModels/VenueFormViewModel.cs`, `SongFormViewModel.cs` |
| Tests | `Tests/Unit/ViewModels/VenueMapPickerViewModelTests.cs`, `YouTubeSearchViewModelTests.cs` |

Rules:
- `IMessenger` is injected (registered in `MauiProgram.cs`); never use `WeakReferenceMessenger.Default` inside a ViewModel. Tests pass `new WeakReferenceMessenger()`.
- The caller registers before navigating; a request id distinguishes callers when the same picker can be opened more than once.
