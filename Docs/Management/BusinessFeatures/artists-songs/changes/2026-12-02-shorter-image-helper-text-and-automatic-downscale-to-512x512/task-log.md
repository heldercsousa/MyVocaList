# Task Log — shorter image helper text and automatic downscale

## Implementation (2026-12-10) — Status: To Review
REQ-IMGH-01..03. Commit 1da57f30, merged to develop. 2,390 tests passed and the Android build had 0 errors.

Emulator: a 2000x1000 upload was stored as 512x256 with both edges kept. The form and list previews still crop to fit their frame.

### Changed files
- Domain/Rules/ImageReferenceRules.cs
- Domain/ServicesInterfaces/IImageProcessor.cs
- MyVocaList/UI/Services/PlatformImageProcessor.cs
- MyVocaList/UI/ViewModels/ArtistFormViewModel.cs
- MyVocaList/UI/ViewModels/SongFormViewModel.cs
- Services/ImageStore.cs
- Tests/Unit/Domain/ImageReferenceRulesTests.cs, Tests/Unit/Services/ImageStoreTests.cs, Tests/Unit/Services/ImageStoreVenueTests.cs, Tests/Unit/ViewModels picture tests

## Helper line over a preview picture — Status: To Review
Commit 57499bd9 (REQ-IMGH-01): the line stayed visible when a preview picture was shown. Tests seen failing first; 2,394 passed.

### Changed files
- MyVocaList/UI/ViewModels/ArtistFormViewModel.cs
- MyVocaList/UI/ViewModels/SongFormViewModel.cs
- Tests/Unit/ViewModels/ArtistFormViewModelImageTests.cs
- Tests/Unit/ViewModels/SongFormViewModelPictureTests.cs
