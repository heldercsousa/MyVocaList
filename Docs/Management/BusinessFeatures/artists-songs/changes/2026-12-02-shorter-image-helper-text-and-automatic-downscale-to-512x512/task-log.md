# Task Log — shorter image helper text and automatic downscale

## Implementation (2026-12-10) — Status: To Review
REQ-IMGH-01..03. Commit 1da57f30, merged to develop. 2,390 tests passed and the Android build had 0 errors.

Not verified yet: the resize on a device (`FitJpeg`).

### Changed files
- Domain/Rules/ImageReferenceRules.cs
- Domain/ServicesInterfaces/IImageProcessor.cs
- MyVocaList/UI/Services/PlatformImageProcessor.cs
- MyVocaList/UI/ViewModels/ArtistFormViewModel.cs
- MyVocaList/UI/ViewModels/SongFormViewModel.cs
- Services/ImageStore.cs
- Tests/Unit/Domain/ImageReferenceRulesTests.cs, Tests/Unit/Services/ImageStoreTests.cs, Tests/Unit/Services/ImageStoreVenueTests.cs, Tests/Unit/ViewModels picture tests
