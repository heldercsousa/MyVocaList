# queue-management task-log

> Verification entry for T-060 (documentation half). Emulator results are in section 4; device-pass bugs in section 6. Commit-to-task mapping is by commit order and wave; commits do not carry task ids.

## Task: T-060 verification and AC traceability
**Status:** To Review (documentation; device pass done 2026-12-21, REQ-QUEUE-43/44 UNVERIFIED; Rebuild Test pending)
**Completed:** 2026-12-20

### Changed files
- `Docs/Management/BusinessFeatures/queue-management/task-log.md`
- `MyVocaList.sln`

## 1. What shipped, per wave

### Wave 1 - Domain and contracts (T-002 .. T-005)

| Commit | Subject |
|--------|---------|
| c72ed7aa | feat: queue result and input records |
| 3fc6e7b8 | feat: queue mode enum and entry status rename |
| efa1cb14 | feat: queue snapshot records and undo/estimate interfaces |
| 232857bc | feat: queue entity fields for rounds, ready and paused time |

### Changed files
- c72ed7aa feat: queue result and input records
  - `Domain/ReadModels/EstimateInput.cs`
  - `Domain/ReadModels/EventInput.cs`
  - `Domain/ReadModels/PromotionResult.cs`
  - `Domain/ReadModels/UndoActionKind.cs`
- 3fc6e7b8 feat: queue mode enum and entry status rename
  - `Contracts/Enums/QueueEntryStatus.cs`
  - `Contracts/Enums/QueueMode.cs`
  - `Infra/EntityEFConfig/QueueEntryConfiguration.cs`
- efa1cb14 feat: queue snapshot records and undo/estimate interfaces
  - `Domain/ReadModels/QueueEntryView.cs`
  - `Domain/ReadModels/QueueSnapshot.cs`
  - `Domain/ServicesInterfaces/IQueueEstimateService.cs`
  - `Domain/ServicesInterfaces/IQueueUndoService.cs`
- 232857bc feat: queue entity fields for rounds, ready and paused time
  - `Domain/Entities/Event.cs`
  - `Domain/Entities/QueueEntry.cs`
  - `Infra/EntityEFConfig/QueueEntryConfiguration.cs`
  - `Infra/EntityEFConfig/QueueManagementEventConfiguration.cs`

### Wave 2 - Infra, estimate and guards (T-010 .. T-026)

| Commit | Subject |
|--------|---------|
| 570dedbe | feat: queue estimate service |
| 5fad6bc3 | feat: retire legacy Event and EventParticipation, queue EF config and migration |
| 6da80ff1 | feat: queue entry repository |
| b82eb06c | feat: event repository |
| b2e7eb6f | feat: block deleting a person with queue history |

### Changed files
- 570dedbe feat: queue estimate service
  - `Services/QueueEstimateService.cs`
  - `Tests/Unit/Services/QueueEstimateServiceTests.cs`
- 5fad6bc3 feat: retire legacy Event and EventParticipation, queue EF config and migration
  - `Domain/Entity/Event.cs`
  - `Domain/Entity/EventParticipation.cs`
  - `Domain/Entity/Venue.cs`
  - `Infra/AppDbContext.cs`
  - `Infra/EntityEFConfig/EventConfiguration.cs`
  - `Infra/EntityEFConfig/EventParticipationConfiguration.cs`
  - `Infra/EntityEFConfig/QueueEntryConfiguration.cs`
  - `Infra/EntityEFConfig/QueueManagementEventConfiguration.cs`
  - `Infra/Migrations/20261220011012_RetireLegacyEventAndRestrictVenueFk.Designer.cs`
  - `Infra/Migrations/20261220011012_RetireLegacyEventAndRestrictVenueFk.cs`
  - `Infra/Migrations/AppDbContextModelSnapshot.cs`
  - `Tests/Integration/Migrations/QueueManagementMigrationTests.cs`
  - `Tests/Integration/Repositories/QueueModelConfigurationTests.cs`
  - `Tests/Integration/Repositories/VenueQueueEventGuardTests.cs`
- 6da80ff1 feat: queue entry repository
  - `Domain/RepositoryInterface/IQueueEntryRepository.cs`
  - `Infra/Repository/QueueEntryRepository.cs`
  - `Tests/Integration/Repositories/QueueEntryRepositoryTests.cs`
- b82eb06c feat: event repository
  - `Contracts/DTOs/List/EventListItemDto.cs`
  - `Domain/RepositoryInterface/IEventRepository.cs`
  - `Infra/Repository/EventRepository.cs`
  - `Tests/Integration/Repositories/EventRepositoryTests.cs`
- b2e7eb6f feat: block deleting a person with queue history
  - `Docs/Management/BACKLOG.md`
  - `Docs/Management/BusinessFeatures/persons/changes/2026-12-19-person-delete-blocked-by-queue-history/README.md`
  - `MyVocaList.sln`
  - `Services/PersonService.cs`
  - `Tests/Infrastructure/UnitOfWorkMocks.cs`
  - `Tests/Unit/Services/PersonServiceQueueGuardTests.cs`

### Wave 3 - Services (T-030 .. T-040)

| Commit | Subject |
|--------|---------|
| 2edc8899 | feat: IEventService CRUD, delete guards and list |
| d2ae76fc | feat: IQueueService add singer |
| b404f373 | feat: IEventService lifecycle with paused-time accounting |
| 536d42f3 | feat: IQueueService promotion and Ready-check |
| d135ce66 | feat: IQueueService finish, absent and remove |
| 8302de79 | feat: IQueueService reorder and move to end |
| 1b75fde7 | feat: IQueueService song per entry |
| 469e1704 | feat: IQueueUndoService with Id-matching fix in QueueService |
| b918e15e | feat: live queue snapshot |

### Changed files
- 2edc8899 feat: IEventService CRUD, delete guards and list
  - `Domain/ServicesInterfaces/IEventService.cs`
  - `Services/EventService.cs`
  - `Tests/Unit/Services/EventServiceCrudTests.cs`
- d2ae76fc feat: IQueueService add singer
  - `.claude/exception-registry.md`
  - `Domain/ServicesInterfaces/IQueueService.cs`
  - `Services/QueueService.cs`
  - `Tests/Architecture/UnitOfWorkReadScopeTests.cs`
  - `Tests/Unit/Services/QueueServiceAddTests.cs`
- b404f373 feat: IEventService lifecycle with paused-time accounting
  - `Services/EventService.cs`
  - `Tests/Unit/Services/EventServiceLifecycleTests.cs`
- 536d42f3 feat: IQueueService promotion and Ready-check
  - `.claude/exception-registry.md`
  - `Services/QueueService.Promotion.cs`
  - `Services/QueueService.cs`
  - `Tests/Architecture/UnitOfWorkReadScopeTests.cs`
  - `Tests/Unit/Services/QueueServicePromotionTests.cs`
- d135ce66 feat: IQueueService finish, absent and remove
  - `Services/QueueService.cs`
  - `Tests/Unit/Services/QueueServiceFinishAbsentTests.cs`
- 8302de79 feat: IQueueService reorder and move to end
  - `Services/QueueService.Ordering.cs`
  - `Services/QueueService.cs`
  - `Tests/Unit/Services/QueueServiceOrderingTests.cs`
- 1b75fde7 feat: IQueueService song per entry
  - `Domain/RepositoryInterface/ISongRepository.cs`
  - `Infra/Repository/SongRepository.cs`
  - `Services/QueueService.cs`
  - `Tests/Integration/Repositories/SongRepositoryQueuePickerTests.cs`
  - `Tests/Integration/UnitOfWork/SongServiceNewArtistUnitOfWorkTests.cs`
  - `Tests/Unit/Services/QueueServiceSongTests.cs`
- 469e1704 feat: IQueueUndoService with Id-matching fix in QueueService
  - `.claude/exception-registry.md`
  - `Services/QueueService.Ordering.cs`
  - `Services/QueueService.Promotion.cs`
  - `Services/QueueService.cs`
  - `Services/QueueUndoService.cs`
  - `Tests/Architecture/UnitOfWorkReadScopeTests.cs`
  - `Tests/Integration/UnitOfWork/QueueUndoRoundTripTests.cs`
  - `Tests/Unit/Services/QueueUndoServiceTests.cs`
- b918e15e feat: live queue snapshot
  - `Services/QueueService.Snapshot.cs`
  - `Services/QueueService.cs`
  - `Tests/Integration/UnitOfWork/QueueSnapshotPersistenceTests.cs`
  - `Tests/Unit/Services/QueueServiceSnapshotTests.cs`

### Wave 4 - Registration and UI foundations (T-043 .. T-046)

| Commit | Subject |
|--------|---------|
| 64132341 | feat: register queue repositories and services |
| caa4a855 | feat: queue route constants |
| a5940e27 | feat: screen-awake service |
| 9ebbf267 | feat: adapt CurrentSingerCard for the Now Singing card |

### Changed files
- 64132341 feat: register queue repositories and services
  - `MyVocaList/Extensions/ServiceCollectionExtensions.cs`
  - `Tests/Unit/DependencyInjection/QueueRegistrationTests.cs`
- caa4a855 feat: queue route constants
  - `MyVocaList/Navigation/Routes.cs`
- a5940e27 feat: screen-awake service
  - `Domain/ServicesInterfaces/IScreenAwakeService.cs`
  - `MyVocaList/Extensions/ServiceCollectionExtensions.cs`
  - `Services/ScreenAwakeService.cs`
- 9ebbf267 feat: adapt CurrentSingerCard for the Now Singing card
  - `MyVocaList/UI/Components/CurrentSingerCard.xaml`
  - `MyVocaList/UI/Components/CurrentSingerCard.xaml.cs`

### Wave 5 - UI pages, sheets and live behavior (T-041a .. T-055)

| Commit | Subject |
|--------|---------|
| 5ad2e150 | feat: EventFormViewModel |
| 673839ae | feat: QueueViewModel events list |
| cb48ad92 | feat: QueueLiveViewModel core |
| 95f86cb8 | feat: QueuePage events list |
| da97990b | feat: queue-management T-042a2 venue picker members on EventFormViewModel |
| 43bfc42f | docs: queue-management T-001 drag verdict |
| 2a247aba | feat: EventFormPage |
| 200884ca | feat: QueueLivePage shell |
| e41910f8 | feat: Now Singing actions |
| 97a05b76 | feat: QueuePerformanceViewModel |
| fb2761bd | feat: Ready-check sheet |
| c438dd24 | feat: end-event confirmation sheet |
| cf3cd9a4 | feat: QueuePerformancePage |
| f4a710eb | feat: Up Next list with reorder |
| 923148c1 | feat: song picker sheet |
| 2a9d4f33 | feat: add-singer sheet |
| dcef6c85 | feat: register AddSingerSheet and SongPicker sheet ViewModels |
| e2db433a | feat: queue routes and flyout entry |
| c9fcb0fc | feat: hook up add-singer, song-picker, ready-check and end-event sheets on the live queue page |
| 1e026515 | feat: primary state-driven button on the live queue page |
| e1ec4401 | feat: undo control and paused/finished states |

### Changed files
- 5ad2e150 feat: EventFormViewModel
  - `MyVocaList/UI/ViewModels/EventFormViewModel.cs`
  - `Tests/Unit/ViewModels/EventFormViewModelTests.cs`
- 673839ae feat: QueueViewModel events list
  - `MyVocaList/UI/ViewModels/QueueViewModel.cs`
  - `Tests/Architecture/NoNativeDialogsTests.cs`
  - `Tests/Unit/ViewModels/QueueViewModelTests.cs`
- cb48ad92 feat: QueueLiveViewModel core
  - `MyVocaList/UI/ViewModels/QueueLiveViewModel.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelTests.cs`
- 95f86cb8 feat: QueuePage events list
  - `MyVocaList/MauiProgram.cs`
  - `MyVocaList/UI/Pages/Queue/QueuePage.xaml`
  - `MyVocaList/UI/Pages/Queue/QueuePage.xaml.cs`
- da97990b feat: queue-management T-042a2 venue picker members on EventFormViewModel
  - `MyVocaList/UI/ViewModels/EventFormViewModel.cs`
  - `Tests/Unit/ViewModels/EventFormViewModelTests.cs`
- 43bfc42f docs: queue-management T-001 drag verdict
  - `Docs/Management/BusinessFeatures/queue-management/findings.md`
- 2a247aba feat: EventFormPage
  - `MyVocaList/MauiProgram.cs`
  - `MyVocaList/UI/Pages/Queue/EventFormPage.xaml`
  - `MyVocaList/UI/Pages/Queue/EventFormPage.xaml.cs`
- 200884ca feat: QueueLivePage shell
  - `.claude/library/component-safety-gate.md`
  - `MyVocaList/MauiProgram.cs`
  - `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml`
  - `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml.cs`
- e41910f8 feat: Now Singing actions
  - `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml`
  - `MyVocaList/UI/ViewModels/QueueLiveViewModel.NowSinging.cs`
  - `MyVocaList/UI/ViewModels/QueueLiveViewModel.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelNowSingingTests.cs`
- 97a05b76 feat: QueuePerformanceViewModel
  - `MyVocaList/UI/ViewModels/QueuePerformanceViewModel.cs`
  - `Tests/Unit/ViewModels/QueuePerformanceViewModelTests.cs`
- fb2761bd feat: Ready-check sheet
  - `MyVocaList/UI/Components/Sheets/ReadyCheckSheet.xaml`
  - `MyVocaList/UI/Components/Sheets/ReadyCheckSheet.xaml.cs`
  - `MyVocaList/UI/ViewModels/QueueLiveViewModel.ReadyCheck.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelReadyCheckTests.cs`
- c438dd24 feat: end-event confirmation sheet
  - `MyVocaList/UI/Components/Sheets/EndEventConfirmSheet.xaml`
  - `MyVocaList/UI/Components/Sheets/EndEventConfirmSheet.xaml.cs`
  - `MyVocaList/UI/ViewModels/QueueLiveViewModel.EndEvent.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelEndEventTests.cs`
- cf3cd9a4 feat: QueuePerformancePage
  - `MyVocaList/MauiProgram.cs`
  - `MyVocaList/UI/Pages/Queue/QueuePerformancePage.xaml`
  - `MyVocaList/UI/Pages/Queue/QueuePerformancePage.xaml.cs`
- f4a710eb feat: Up Next list with reorder
  - `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml`
  - `MyVocaList/UI/Pages/Queue/UpNextDragBehavior.cs`
  - `MyVocaList/UI/ViewModels/QueueLiveViewModel.UpNext.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelUpNextTests.cs`
- 923148c1 feat: song picker sheet
  - `MyVocaList/UI/Components/Sheets/SongPickerSheet.xaml`
  - `MyVocaList/UI/Components/Sheets/SongPickerSheet.xaml.cs`
  - `MyVocaList/UI/ViewModels/SongPickerSheetViewModel.cs`
  - `Tests/Unit/ViewModels/SongPickerSheetViewModelTests.cs`
- 2a9d4f33 feat: add-singer sheet
  - `MyVocaList/UI/Components/Sheets/AddSingerSheet.xaml`
  - `MyVocaList/UI/Components/Sheets/AddSingerSheet.xaml.cs`
  - `MyVocaList/UI/ViewModels/AddSingerSheetViewModel.cs`
  - `Tests/Unit/ViewModels/AddSingerSheetViewModelTests.cs`
- dcef6c85 feat: register AddSingerSheet and SongPicker sheet ViewModels
  - `MyVocaList/MauiProgram.cs`
- e2db433a feat: queue routes and flyout entry
  - `MyVocaList/AppShell.xaml.cs`
  - `MyVocaList/Navigation/NavigationConfig.cs`
- c9fcb0fc feat: hook up add-singer, song-picker, ready-check and end-event sheets on the live queue page
  - `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml`
  - `MyVocaList/UI/ViewModels/QueueLiveViewModel.Sheets.cs`
  - `MyVocaList/UI/ViewModels/QueueLiveViewModel.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelEndEventTests.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelNowSingingTests.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelReadyCheckTests.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelSheetsTests.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelTests.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelUpNextTests.cs`
- 1e026515 feat: primary state-driven button on the live queue page
  - `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml`
  - `MyVocaList/UI/ViewModels/QueueLiveViewModel.Primary.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelPrimaryButtonTests.cs`
- e1ec4401 feat: undo control and paused/finished states
  - `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml`
  - `MyVocaList/UI/ViewModels/QueueLiveViewModel.Undo.cs`
  - `MyVocaList/UI/ViewModels/QueueLiveViewModel.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelEndEventTests.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelNowSingingTests.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelPrimaryButtonTests.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelReadyCheckTests.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelSheetsTests.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelTests.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelUndoTests.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelUpNextTests.cs`

## 2. AC traceability matrix (REQ-QUEUE-01 .. REQ-QUEUE-56)

Test names are `Class.Method` under `Tests/`, found by their `[AC] REQ-QUEUE-NN` comments.

| AC ID | Criterion | Implementation location | Test method |
|-------|-----------|-------------------------|-------------|
| REQ-QUEUE-01 | The system SHALL show `QueuePage` as a CRUD list of events ordered by scheduled start, newest first, loaded off the UI thread with the shimmer pattern used by the Venu... | QueueViewModel.cs, QueuePage.xaml | `EventRepositoryTests.GetPagedForListAsync_OrdersByScheduledStartDescending`; `EventRepositoryTests.NameExistsAtVenueOnDateAsync_DifferentCaseAndAccent_ReturnsTrue`; `EventRepositoryTests.NameExistsAtVenueOnDateAsync_SameNameOtherDate_ReturnsFalse`; `EventServiceCrudTests.GetPagedForListAsync_DelegatesToRepository_ReturnsItemsAndTotal`; `QueueViewModelTests.Load_UsesCrudListBaseOffUiThread_ShimmerFlag` |
| REQ-QUEUE-02 | WHEN the admin taps the FAB, the system SHALL open the event form page and, on valid save, create the event with status Created, an empty queue, and the chosen mode. | EventFormViewModel.cs, EventFormPage.xaml, Services/EventService.cs | `EventFormViewModelTests.ClearVenue_ResetsIdAndName`; `EventFormViewModelTests.Save_AfterPickingVenue_SendsPickedVenueId`; `EventFormViewModelTests.Save_ServiceReturnsFieldMessage_ShownUnderField`; `EventFormViewModelTests.Save_Valid_CallsCreateAsync_AndCloses`; `EventFormViewModelTests.SelectVenue_SetsIdAndName_ClearsError`; `EventFormViewModelTests.VenueOptionSource_ReturnsMatches`; `EventServiceCrudTests.CreateAsync_DuplicateNameSameVenueDate_Fails`; `EventServiceCrudTests.CreateAsync_EmptyName_Fails_NameIsRequired`; `EventServiceCrudTests.CreateAsync_EndAfter24Hours_Fails`; `EventServiceCrudTests.CreateAsync_EndBefore15Minutes_Fails`; `EventServiceCrudTests.CreateAsync_NameOf101Chars_Fails_Max100`; `EventServiceCrudTests.CreateAsync_UnknownVenue_Fails_SelectAVenue`; `EventServiceCrudTests.CreateAsync_Valid_CreatesCreatedEventWithMode` |
| REQ-QUEUE-02a | An event SHALL be editable ONLY while its status is Created. WHEN the admin opens a Created event from its row menu, the system SHALL open the event form prefilled and... | EventFormViewModel.cs, EventFormPage.xaml, Services/EventService.cs | `EventFormViewModelTests.Load_EditMode_PrefillsVenueName`; `EventFormViewModelTests.OpenForNonCreatedEvent_IsRefusedByService_MessageShown`; `EventFormViewModelTests.Save_EditMode_CallsUpdateAsync_PrefilledFromEvent`; `EventServiceCrudTests.UpdateAsync_Created_UpdatesFields`; `EventServiceCrudTests.UpdateAsync_StartedPausedFinished_Fails_OnlyCreatedCanBeEdited`; `QueueViewModelTests.IsEditVisible_OnlyForCreated` |
| REQ-QUEUE-03 | WHEN the admin taps an event row, the system SHALL open the live screen for that event. | QueueViewModel.cs, QueuePage.xaml | `QueueViewModelTests.TapRow_NavigatesToLiveScreenWithEventId` |
| REQ-QUEUE-04 | An event SHALL be deletable ONLY when its status is Created AND it has zero queue entries (no performance activity). WHEN the admin deletes such an event, the system S... | Services/EventService.cs (DeleteAsync), QueueViewModel.cs | `EventRepositoryTests.GetPagedForListAsync_ProjectsEntryCount`; `EventServiceCrudTests.DeleteAsync_CreatedNoEntries_Deletes`; `QueueViewModelTests.Delete_Confirmed_CallsDeleteAsync_AndReloads` |
| REQ-QUEUE-04a | IF the admin deletes a Started or Paused event, THEN `IEventService.DeleteAsync` SHALL return a failure with the message "End the event before deleting it" and change ... | Services/EventService.cs (DeleteAsync), QueueViewModel.cs | `EventServiceCrudTests.DeleteAsync_StartedOrPaused_Fails_EndTheEventFirst` |
| REQ-QUEUE-04b | IF the admin deletes a Finished event, THEN `IEventService.DeleteAsync` SHALL return a failure with the message "A finished event keeps its history and cannot be delet... | Services/EventService.cs (DeleteAsync), QueueViewModel.cs | `EventServiceCrudTests.DeleteAsync_Finished_Fails` |
| REQ-QUEUE-04c | IF the admin deletes a Created event that has at least one queue entry (in any entry status), THEN `IEventService.DeleteAsync` SHALL return a failure with the message ... | Infra/Repository/QueueEntryRepository.cs (AnyForPersonAsync), Services PersonService delete guard | `EventServiceCrudTests.DeleteAsync_CreatedWithEntries_Fails`; `QueueEntryRepositoryTests.AnyForEventAsync_EntryInAnyStatus_ReturnsTrue` |
| REQ-QUEUE-04d | The row menu SHALL offer Delete only for a deletable event (REQ-QUEUE-04); for any other event Delete SHALL be hidden. IF a delete is nevertheless refused by the servi... | Services/EventService.cs (DeleteAsync), QueueViewModel.cs | `QueueViewModelTests.Delete_ServiceRefuses_ShowsServiceMessageInFeedbackLine`; `QueueViewModelTests.IsDeleteVisible_OnlyCreatedWithZeroEntries` |
| REQ-QUEUE-05 | The system SHALL have no events page other than `QueuePage`. The legacy `Event` + `EventParticipation` entities and tables SHALL be removed by an EF migration, after `... | Infra migration RetireLegacyEventAndRestrictVenueFk | `VenueQueueEventGuardTests.LegacyTables_AreDropped` |
| REQ-QUEUE-06 | WHEN the admin taps "Start event" on a Created event, the system SHALL set status Started, record the actual start timestamp and enable all live actions. Starting an e... | Services/EventService.cs (StartAsync), QueueLiveViewModel.Primary.cs | `EventServiceLifecycleTests.StartAsync_Created_SetsStartedAndActualStart_PromotesNobody`; `EventServiceLifecycleTests.StartAsync_EmptyQueue_Succeeds`; `QueueLiveViewModelPrimaryButtonTests.StartEvent_CallsStartAsync_NotPromote` |
| REQ-QUEUE-06a | IF another event is Started or Paused, THEN starting this event SHALL be rejected with the message "Another event is running. End it first." and change nothing. At mos... | Services/EventService.cs (StartAsync), QueueLiveViewModel.Primary.cs | `EventRepositoryTests.StartIfNoneRunningAsync_OtherEventPaused_ReturnsFalseAndChangesNothing`; `EventServiceLifecycleTests.StartAsync_OtherEventRunning_Fails_AnotherEventIsRunning`; `QueueLiveViewModelPrimaryButtonTests.StartEvent_OtherRunning_ShowsMessage` |
| REQ-QUEUE-07 | WHEN the admin pauses a Started event, the system SHALL set status Paused and freeze the Now Singing timer and the elapsed clock. | Services/EventService.cs (PauseAsync/ResumeAsync/FinishAsync), Services/QueueService*.cs, QueueLiveViewModel.Undo.cs | `EventServiceLifecycleTests.PauseAsync_NotStarted_Fails`; `EventServiceLifecycleTests.PauseAsync_Started_SetsPausedAtNow` |
| REQ-QUEUE-07a | WHILE the event is Paused, the system SHALL block Finish, promotion of any singer, and Absent of the Now Singing entry (each rejected with the message "Resume the even... | Services/EventService.cs (PauseAsync/ResumeAsync/FinishAsync), Services/QueueService*.cs, QueueLiveViewModel.Undo.cs | `QueueLiveViewModelUndoTests.Paused_BlocksFinishAndPromoteButtons_AllowsAddAndReady`; `QueueServiceAddTests.AddNewSingerAsync_Paused_Allowed`; `QueueServiceFinishAbsentTests.FinishSingerAsync_EventPaused_ReturnsBlocked_ResumeTheEventFirst`; `QueueServiceFinishAbsentTests.MarkAbsentAsync_SingingPaused_Blocked`; `QueueServiceFinishAbsentTests.MarkAbsentAsync_WaitingRowWhileCreatedStartedPaused_Allowed`; `QueueServicePromotionTests.PromoteNextAsync_EventPaused_ReturnsBlocked_ResumeTheEventFirst`; `QueueServiceSongTests.SetSongAsync_Paused_Allowed` |
| REQ-QUEUE-08 | WHEN the admin resumes a Paused event, the system SHALL set status Started and continue the frozen timers from their frozen values (paused time excluded from durations). | Services/EventService.cs (PauseAsync/ResumeAsync/FinishAsync), Services/QueueService*.cs, QueueLiveViewModel.Undo.cs | `EventServiceLifecycleTests.ResumeAsync_Paused_AddsClosedPauseToAccumulated_AndToSingingEntry` |
| REQ-QUEUE-09 | WHEN the admin ends a Started or Paused event, the system SHALL ask for confirmation in an `SfBottomSheet` and, on confirmation, set status Finished, record the actual... | Services/EventService.cs (PauseAsync/ResumeAsync/FinishAsync), Services/QueueService*.cs, QueueLiveViewModel.Undo.cs | `EventServiceLifecycleTests.FinishAsync_OpenPause_FoldsIntoAccumulatedAndEntryPaused`; `EventServiceLifecycleTests.FinishAsync_StoresNoStats`; `EventServiceLifecycleTests.FinishAsync_WaitingEntriesStayWaiting`; `EventServiceLifecycleTests.FinishAsync_WhileSinging_MarksDoneWithDurationAndAppendsNoEntry`; `QueueLiveViewModelEndEventTests.EndEvent_Cancelled_NoCall`; `QueueLiveViewModelEndEventTests.EndEvent_Confirmed_CallsFinishAsync_ThenReadOnly`; `QueueServiceSnapshotTests.Snapshot_FinishedEvent_ShowsDerivedStats_NothingStored` |
| REQ-QUEUE-10 | WHILE the event is Finished, the system SHALL disable every mutating action, including Undo. | Services/EventService.cs (PauseAsync/ResumeAsync/FinishAsync), Services/QueueService*.cs, QueueLiveViewModel.Undo.cs | `EventServiceLifecycleTests.AnyMutationOnFinishedEvent_IsRejected`; `QueueLiveViewModelUndoTests.Finished_AllMutatingControlsDisabled_IncludingUndo_UndoHidden` |
| REQ-QUEUE-11 | The live screen SHALL show a header with: event name, a status chip (Created, LIVE, Paused or Finished), elapsed time (mm:ss, or h:mm:ss from one hour), the Estimated ... | QueueService.Snapshot.cs, QueueLiveViewModel.cs, QueueLivePage.xaml | `QueueLiveViewModelTests.Header_BindsSnapshotFields`; `QueueServiceSnapshotTests.Snapshot_Elapsed_NowMinusStartMinusPaused_ZeroWhileCreated`; `QueueServiceSnapshotTests.Snapshot_Header_CountsWaitingDoneAbsent` |
| REQ-QUEUE-12 | The live screen SHALL show a Now Singing card (adapted `CurrentSingerCard`) with: singer name, song (title and artist, or the text "No song"), a running performance ti... | QueueLiveViewModel.NowSinging.cs, QueueLivePage.xaml | `QueueLiveViewModelNowSingingTests.Finish_CallsFinishSingerAsync_RendersPromotionResult`; `QueueLiveViewModelNowSingingTests.NoSong_ShowsNoSongText`; `QueueLiveViewModelNowSingingTests.NobodySinging_ShowsNobodyOnStage` device 2026-12-21: see section 4 |
| REQ-QUEUE-13 | The live screen SHALL show an Up Next list of Waiting entries in queue order. Rows at positions 1 to 3 SHALL use the highlighted container color and a position badge; ... | QueueService.Snapshot.cs, QueueLiveViewModel.cs, QueueLivePage.xaml | `QueueLiveViewModelTests.UpNext_First3Highlighted_LaterCollapsedByDefault`; `QueueServiceSnapshotTests.Snapshot_UpNext_PositionOrder_First3Flagged_LaterRest` device 2026-12-21: PASS (single Waiting list, Next 3 highlighted; see section 6) |
| REQ-QUEUE-14 | The live screen SHALL show expandable "Done" and "Absent" sections, collapsed by default, each titled with its count. | QueueService.Snapshot.cs, QueueLiveViewModel.cs, QueueLivePage.xaml | `QueueLiveViewModelTests.DoneAndAbsentSections_CollapsedWithCountTitles`; `QueueServiceSnapshotTests.Snapshot_DoneAndAbsentLists` device 2026-12-21: Done row seen, not draggable; Absent section UNVERIFIED |
| REQ-QUEUE-15 | The live screen SHALL show an add-singer button within the bottom app bar (visible without scrolling) in every event status except Finished. | QueueLiveViewModel.Undo.cs, QueueLivePage.xaml | `QueueLiveViewModelUndoTests.AddSingerButton_VisibleExceptWhenFinished` |
| REQ-QUEUE-16 | WHEN the queue contents change by any action in this spec, the live screen SHALL update counts, round and Estimated completion within 200 ms of the action completing, ... | QueueService.Snapshot.cs, QueueLiveViewModel.cs, QueueLivePage.xaml | `QueueLiveViewModelTests.Refresh_After_AnyAction_UpdatesCountsRoundEstimate`; `QueueServiceSnapshotTests.Snapshot_AfterAnyMutation_ReflectsNewCountsWithoutRefresh` device 2026-12-21: PASS (Elapsed header ticks, counts update) |
| REQ-QUEUE-17 | WHEN the admin taps the Now Singing card body, the system SHALL open the performance view with large Finish, Absent and Change song buttons and the timer. In Mechanica... | QueuePerformanceViewModel.cs, QueuePerformancePage.xaml | `QueuePerformanceViewModelTests.Bandoke_ShowsSongAndLyricsArea_NoVideoPanel`; `QueuePerformanceViewModelTests.Return_DoesNotAlterState` device 2026-12-21: PASS opens from Now Singing card, timer ticks, No video, Absent works; Finish on that screen UNVERIFIED |
| REQ-QUEUE-17a | IF the Now Singing entry has no song, or the song has no video, THEN the performance view SHALL show the text "No video" (Mechanical Karaoke) or "No song selected" (Ba... | QueuePerformanceViewModel.cs, QueuePerformancePage.xaml | `QueuePerformanceViewModelTests.Bandoke_NoSong_ShowsNoSongSelected`; `QueuePerformanceViewModelTests.Buttons_StillCallFinishAbsentChangeSong_WithoutSong`; `QueuePerformanceViewModelTests.Mechanical_NoSong_ShowsNoVideo`; `QueuePerformanceViewModelTests.Mechanical_SongWithoutVideo_ShowsNoVideo` |
| REQ-QUEUE-17b | The live screen SHALL provide event controls in a top app bar menu: Pause (while Started), Resume (while Paused), End event (while Started or Paused). While Created th... | QueueLiveViewModel.cs (menu), QueueLivePage.xaml | `QueueLiveViewModelTests.Menu_Pause_WhileStarted_Resume_WhilePaused_End_WhileStartedOrPaused` |
| REQ-QUEUE-18 | WHEN a singer is finished, the system SHALL record the end timestamp and duration, mark the entry Done, and append a new Waiting entry for the same person at the end o... | QueueService.cs (FinishSingerAsync, RemoveAsync, MarkAbsentAsync) | `QueueManagementMigrationTests.DoneAndNextRoundWaiting_ForSamePerson_Coexist`; `QueueServiceFinishAbsentTests.FinishSingerAsync_CalledTwice_AppendsExactlyOneWaitingEntry`; `QueueServiceFinishAbsentTests.FinishSingerAsync_Singing_MarksDoneWithDuration_AppendsRoundPlusOneWaiting_NoSong_NotReady` |
| REQ-QUEUE-19 | The round number shown in the header SHALL be the round of the Now Singing entry, or, when nobody is singing, the lowest round among Waiting entries; it SHALL be 1 for... | QueueService.Snapshot.cs, QueueLiveViewModel.cs, QueueLivePage.xaml | `QueueServiceSnapshotTests.Snapshot_Round_IsNowSingingRound_ElseLowestWaitingRound_Else1` |
| REQ-QUEUE-19a | WHEN a person with a Done, Absent or Removed entry in this event is added again, the new entry's round SHALL be that person's highest previous round + 1; a person's fi... | QueueService.cs (AddSingerAsync, AddNewSingerAsync), AddSingerSheetViewModel | `QueueEntryRepositoryTests.GetMaxRoundAsync_CountsRemovedAndAbsent`; `QueueServiceAddTests.AddSingerAsync_NewPerson_AppendsWaitingAtEnd_Round1`; `QueueServiceAddTests.AddSingerAsync_PersonWithDoneRound1_GetsRound2`; `QueueServiceAddTests.AddSingerAsync_PersonWithRemovedRound2_GetsRound3` |
| REQ-QUEUE-20 | WHEN the admin removes a Waiting entry, the system SHALL mark it Removed and create no further entries for that person; their Done entries remain in history. Removal S... | QueueService.cs (FinishSingerAsync, RemoveAsync, MarkAbsentAsync) | `QueueServiceFinishAbsentTests.RemoveAsync_Singing_Fails`; `QueueServiceFinishAbsentTests.RemoveAsync_Waiting_MarksRemoved_ClosesPositionGap_NoNewEntry` |
| REQ-QUEUE-21 | WHEN the admin marks the Now Singing entry Absent, the system SHALL mark it Absent, SHALL NOT create a new Waiting entry for that person, and SHALL promote the next si... | QueueService.cs (FinishSingerAsync, RemoveAsync, MarkAbsentAsync) | `QueueLiveViewModelNowSingingTests.Absent_CallsMarkAbsentAsync`; `QueueServiceFinishAbsentTests.MarkAbsentAsync_Singing_MarksAbsent_NoReturnEntry_PromotesNext` |
| REQ-QUEUE-22 | WHEN at least 5 performances are Done **[Claude call]**, the system SHALL compute the average duration over all Done entries of the event and show Estimated completion... | Services/QueueEstimateService.cs | `QueueEstimateServiceTests.GetEstimate_FiveDone_AverageOverAllDone`; `QueueEstimateServiceTests.GetEstimate_NeverEarlierThanNow`; `QueueEstimateServiceTests.GetEstimate_NowBeforeSingingStart_ClampsToNow` |
| REQ-QUEUE-22a | WHILE fewer than 5 performances are Done, the header SHALL show the placeholder "--:--" instead of a time. | Services/QueueEstimateService.cs | `QueueEstimateServiceTests.GetEstimate_FourDone_ReturnsNull`; `QueueServiceSnapshotTests.Snapshot_EstimateNullBelowFiveDone` |
| REQ-QUEUE-22b | WHEN nobody is singing and no entry is Waiting, the header SHALL show the Estimated completion as "--:--" (an empty queue has no estimate). | Services/QueueEstimateService.cs | `QueueEstimateServiceTests.GetEstimate_NothingSingingNothingWaiting_ReturnsNull` |
| REQ-QUEUE-23 | WHILE the event is Paused, the Estimated completion SHALL be frozen. While Paused the estimate SHALL use `PausedAt` in place of now, so the displayed completion time i... | Services/QueueEstimateService.cs | `QueueEstimateServiceTests.GetEstimate_PausedUsesPausedAtInPlaceOfNow_ConstantAcrossTwoNows`; `QueueEstimateServiceTests.GetEstimate_ResumeShiftsLaterByPausedDuration` |
| REQ-QUEUE-24 | The estimate SHALL count only entries present now (this pass); entries that a Finish would append later SHALL NOT be counted. A test with 2 Waiting, 1 Singing and aver... | Services/QueueEstimateService.cs | `QueueEstimateServiceTests.GetEstimate_2Waiting1Singing_Average4Min_Singing1MinElapsed_ReturnsNowPlus11Min`; `QueueEstimateServiceTests.GetEstimate_DoesNotCountEntriesAFinishWouldAppend` |
| REQ-QUEUE-25 | WHEN the admin taps add-singer, the system SHALL open an `SfBottomSheet` with one text field; typing a name SHALL filter existing `Person` rows (database collation, no... | QueueService.cs (AddSingerAsync, AddNewSingerAsync), AddSingerSheetViewModel | `AddSingerSheetViewModelTests.Typing_CallsSearchPersonsAsyncWithMax20`; `QueueLiveViewModelSheetsTests.AddSinger_Tapped_OpensAddSingerSheet` |
| REQ-QUEUE-26 | WHEN the admin picks a match, the system SHALL append a Waiting entry for that person at the end of the queue and close the sheet. | QueueService.cs (AddSingerAsync, AddNewSingerAsync), AddSingerSheetViewModel | `AddSingerSheetViewModelTests.PickMatch_CallsAddSingerAsync_ClosesSheet`; `QueueServiceAddTests.AddNewSingerAsync_Paused_Allowed`; `QueueServiceAddTests.AddSingerAsync_FinishedEvent_Fails_EventIsFinished`; `QueueServiceAddTests.AddSingerAsync_NewPerson_AppendsWaitingAtEnd_Round1` |
| REQ-QUEUE-27 | IF no match exists, THEN the sheet SHALL offer "Add <typed name>"; WHEN tapped, the system SHALL create the `Person` through `IPersonService.CreatePersonAsync` and app... | QueueService.cs (AddSingerAsync, AddNewSingerAsync), AddSingerSheetViewModel | `AddSingerSheetViewModelTests.CreationFails_SheetStaysOpen_ShowsMessage`; `AddSingerSheetViewModelTests.NoMatch_OffersAddTypedName_CallsAddNewSingerAsync`; `QueueServiceAddTests.AddNewSingerAsync_CreatesPersonThenEntry_SameStep`; `QueueServiceAddTests.AddNewSingerAsync_PersonValidationFails_ReturnsMessage_NoEntry` |
| REQ-QUEUE-27a | IF the person already has a Waiting or Singing entry in this event, THEN the system SHALL reject the add with the message "Already in the queue" and not create a secon... | QueueService.cs (AddSingerAsync, AddNewSingerAsync), AddSingerSheetViewModel | `AddSingerSheetViewModelTests.AlreadyInQueue_ShowsMessage_SheetBehaviorPerSpec`; `QueueModelConfigurationTests.QueueEntry_ActiveUniqueIndex_FilterCoversWaitingAndSinging`; `QueueServiceAddTests.AddSingerAsync_AlreadyWaitingOrSinging_Fails_AlreadyInTheQueue` |
| REQ-QUEUE-28 | WHEN the admin finishes or marks absent the Now Singing entry (or taps "Start singer" / "Next singer" with nobody singing), the system SHALL promote the first Waiting ... | QueueService.Promotion.cs, QueueLiveViewModel.UpNext.cs / .ReadyCheck.cs | `QueueServiceFinishAbsentTests.FinishSingerAsync_NextReady_ReturnsPromoted`; `QueueServicePromotionTests.PromoteNextAsync_FirstReady_PromotesAndStartsTimer`; `QueueServicePromotionTests.PromoteNextAsync_NoWaiting_ReturnsNothingToPromote`; `QueueServicePromotionTests.PromoteNextAsync_SomeoneAlreadySinging_Fails` |
| REQ-QUEUE-29 | The first Waiting entry (Next 1) SHALL show a manual "Ready" `SfCheckBox`; the system SHALL store the flag on the entry. Other Waiting entries SHALL NOT show the check... | QueueService.Promotion.cs, QueueLiveViewModel.UpNext.cs / .ReadyCheck.cs | `QueueLiveViewModelUpNextTests.ReadyCheckbox_OnlyOnFirstWaiting`; `QueueLiveViewModelUpNextTests.TickReady_CallsSetReadyAsync_NotUndoable`; `QueueServicePromotionTests.SetReadyAsync_OnlyOnFirstWaiting` |
| REQ-QUEUE-30 | IF the first Waiting entry is not Ready when promotion is due, THEN the system SHALL return a result that makes the UI open an `SfBottomSheet` offering "Move to end of... | QueueService.Promotion.cs, QueueLiveViewModel.UpNext.cs / .ReadyCheck.cs | `QueueLiveViewModelNowSingingTests.Finish_NeedsReadyDecision_SetsCandidateAndAfterFinishTrue_CallsHook`; `QueueLiveViewModelReadyCheckTests.MoveToEndChosen_ReopensIfNeedsReadyAgain_KeepsAfterFinishFlag`; `QueueLiveViewModelReadyCheckTests.NeedsReadyDecision_OpensReadyCheckSheetWithCandidate`; `QueueServiceFinishAbsentTests.FinishSingerAsync_NextNotReady_ReturnsNeedsReadyDecision_DoneAndAppendedStay`; `QueueServicePromotionTests.MoveToEndOfNext3Async_ChainOfThreeNotReady_ReturnsNeedsReadyDecisionWithChangedCandidate`; `QueueServicePromotionTests.MoveToEndOfNext3Async_With2Waiting_MovesToEnd`; `QueueServicePromotionTests.MoveToEndOfNext3Async_With5Waiting_MovesToPosition3_ResetsReady_ReEvaluatesNewFirst`; `QueueServicePromotionTests.PromoteNextAsync_EventPaused_ReturnsBlocked_ResumeTheEventFirst`; `QueueServicePromotionTests.PromoteNextAsync_FirstNotReady_ReturnsNeedsReadyDecisionWithCandidate_ChangesNothing` |
| REQ-QUEUE-30a | WHEN the admin dismisses the Ready-check sheet ("Cancel", back or tap outside), the system SHALL change nothing: nobody is promoted and the finished singer's Done and ... | QueueService.Promotion.cs, QueueLiveViewModel.UpNext.cs / .ReadyCheck.cs | `QueueLiveViewModelReadyCheckTests.Dismiss_Cancel_Back_TapOutside_CallsNoService`; `QueueServiceFinishAbsentTests.FinishSingerAsync_NextNotReady_ReturnsNeedsReadyDecision_DoneAndAppendedStay`; `QueueServicePromotionTests.PromoteNextAsync_FirstNotReady_ReturnsNeedsReadyDecisionWithCandidate_ChangesNothing` |
| REQ-QUEUE-30b | IF exactly one Waiting entry exists and it is not Ready, THEN "Move to end of Next 3" SHALL be a no-op, SHALL NOT loop, and the system SHALL leave the entry first and ... | QueueService.Promotion.cs, QueueLiveViewModel.UpNext.cs / .ReadyCheck.cs | `QueueLiveViewModelReadyCheckTests.NothingToMove_ClosesSheet_ShowsTickReadyOrAddAnotherSinger`; `QueueServiceFinishAbsentTests.FinishSingerAsync_OnlySingerInEvent_ReturnsNeedsReadyDecisionThenNothingToMove`; `QueueServicePromotionTests.MoveToEndOfNext3Async_SingleWaitingNotReady_ReturnsNothingToMove_NoChange`; `QueueServicePromotionTests.MoveToEndOfNext3Async_SoleEntryOwnedByJustFinishedSinger_ReturnsNothingToMove` |
| REQ-QUEUE-31 | WHEN the admin reorders (drag or move actions, REQ-QUEUE-32, 32a..32c) or moves an entry to the end (REQ-QUEUE-42, REQ-QUEUE-30), the moved entry's Ready flag SHALL re... | QueueService.Promotion.cs, QueueLiveViewModel.UpNext.cs / .ReadyCheck.cs | `QueueServiceOrderingTests.MoveAsync_OtherEntryLeavesList_DoesNotResetReady`; `QueueServiceOrderingTests.MoveAsync_ResetsReadyOfMovedEntryOnly`; `QueueServicePromotionTests.MoveToEndOfNext3Async_With5Waiting_MovesToPosition3_ResetsReady_ReEvaluatesNewFirst` |
| REQ-QUEUE-32 | WHEN the admin drags a Waiting row and drops it, the system SHALL reorder the Waiting entries and persist the new order on drop. Singing, Done and Absent entries SHALL... | QueueService.Ordering.cs, QueueLiveViewModel.UpNext.cs, UpNextDragBehavior.cs | `QueueLiveViewModelUpNextTests.Drop_CallsMoveAsyncWithNewIndex_PersistsOnDrop`; `QueueLiveViewModelUpNextTests.NonWaitingRows_NotDraggable`; `QueueServiceOrderingTests.MoveAsync_SingingDoneAbsentEntry_Rejected`; `QueueServiceOrderingTests.MoveAsync_ToIndex_ReordersWaitingContiguously_PersistsPositions` |
| REQ-QUEUE-32a | WHERE the spike fails (conditional on T-001), each Waiting row SHALL offer "Move up", moving it one position earlier; it SHALL be disabled on the first row. | QueueService.Ordering.cs, QueueLiveViewModel.UpNext.cs, UpNextDragBehavior.cs | `QueueServiceOrderingTests.MoveAsync_UpOneAtFirst_NoChange` |
| REQ-QUEUE-32b | WHERE the spike fails, each Waiting row SHALL offer "Move down", moving it one position later; it SHALL be disabled on the last row. | QueueService.Ordering.cs, QueueLiveViewModel.UpNext.cs, UpNextDragBehavior.cs | `QueueServiceOrderingTests.MoveAsync_DownOneAtLast_NoChange` |
| REQ-QUEUE-32c | WHERE the spike fails, each Waiting row SHALL offer "Move to end"; it SHALL be disabled on the last row. | QueueService.Ordering.cs, QueueLiveViewModel.UpNext.cs, UpNextDragBehavior.cs | `QueueServiceOrderingTests.MoveToEndAsync_MovesLast_ResetsReady` |
| REQ-QUEUE-33 | The system SHALL persist the queue order after every mutation so that closing and reopening the app restores the same queue, round and timers (timers are derived from ... | QueueService.Ordering.cs, QueueLiveViewModel.UpNext.cs, UpNextDragBehavior.cs | `QueueEntryRepositoryTests.GetByEventAsync_ReturnsPositionOrder`; `QueueEntryRepositoryTests.UpdateRangeAsync_SetsModifiedAt`; `QueueManagementMigrationTests.M2_Up_AddsColumns_AndDropsPerformanceDurationMinutes`; `QueueServiceOrderingTests.MoveAsync_PositionsStayContiguous`; `QueueServiceOrderingTests.MoveAsync_ToIndex_ReordersWaitingContiguously_PersistsPositions`; `QueueSnapshotPersistenceTests.GetSnapshotAsync_PausedEventReloadedInNewScope_ElapsedAndEstimateUnchanged`; `QueueSnapshotPersistenceTests.Snapshot_QueueSurvivesNewScope_SameOrderRoundTimers` |
| REQ-QUEUE-34 | WHEN the admin taps Change song (on Now Singing) or a Waiting row's song area, the system SHALL open a song picker `SfBottomSheet` over the `Song` catalog filterable b... | QueueService.cs (SetSongAsync), SongPickerSheetViewModel, QueueLiveViewModel.Sheets.cs | `QueueLiveViewModelNowSingingTests.ChangeSong_SetsPickerTargetToSingingEntry`; `QueueLiveViewModelSheetsTests.ChangeSong_OpensPickerForNowSinging`; `QueueLiveViewModelSheetsTests.OpenedFromWaitingRowSongArea_OpensPickerForThatEntry`; `QueueLiveViewModelSheetsTests.SongSaved_RefreshesQueue`; `QueueServiceSongTests.SetSongAsync_FinishedEvent_Fails`; `QueueServiceSongTests.SetSongAsync_Null_ClearsLink`; `QueueServiceSongTests.SetSongAsync_Singing_LinksSong`; `QueueServiceSongTests.SetSongAsync_UnknownSong_Fails`; `QueueServiceSongTests.SetSongAsync_Waiting_LinksSong`; `SongPickerSheetViewModelTests.Filter_ByTitleOrArtist_CallsPickerSearch`; `SongPickerSheetViewModelTests.OpenedFromWaitingRowSongArea_TargetsThatEntry`; `SongPickerSheetViewModelTests.Pick_CallsSetSongAsync`; `SongRepositoryQueuePickerTests.SearchForPicker_ArtistMatchesPerformerInCatalog_ReturnsSong` |
| REQ-QUEUE-35 | The song SHALL be optional on every entry; Finish SHALL work without a song. | QueueService.cs (SetSongAsync), SongPickerSheetViewModel, QueueLiveViewModel.Sheets.cs | `QueueServiceFinishAbsentTests.FinishSingerAsync_WithoutSong_Works`; `SongPickerSheetViewModelTests.NoSong_CallsSetSongAsyncNull` |
| REQ-QUEUE-36 | Each singer's returning entry SHALL start with no song (REQ-QUEUE-18); the previous song remains on the Done entry. | QueueService.cs (SetSongAsync), SongPickerSheetViewModel, QueueLiveViewModel.Sheets.cs | `QueueServiceSongTests.FinishedSinger_NextRoundEntry_HasNoSong_PreviousSongStaysOnDone` |
| REQ-QUEUE-37 | The live screen SHALL show an Undo control in the bottom app bar, enabled only while an undo target exists. | Services/QueueUndoService.cs, QueueLiveViewModel.Undo.cs | `QueueLiveViewModelUndoTests.UndoButton_EnabledOnlyWhenCanUndo`; `QueueServiceSnapshotTests.Snapshot_CanUndoMirrorsUndoService` |
| REQ-QUEUE-38 | The undoable actions are exactly: Finish, Absent (Now Singing or Waiting), move/reorder, Remove, Add singer. The following SHALL NOT be undoable and SHALL NOT replace ... | Services/QueueUndoService.cs, QueueLiveViewModel.Undo.cs | `QueueServiceAddTests.AddSingerAsync_CapturesUndoAdd`; `QueueServiceFinishAbsentTests.FinishSingerAsync_CapturesUndoFinish_WithCreatedEntryId`; `QueueServiceFinishAbsentTests.MarkAbsentAsync_CapturesUndoAbsent`; `QueueServiceFinishAbsentTests.RemoveAsync_CapturesUndoRemove`; `QueueServiceOrderingTests.MoveAsync_CapturesUndoMove`; `QueueServiceSongTests.SetSongAsync_DoesNotCaptureUndo_NorClearTarget`; `QueueUndoServiceTests.Capture_ReadyTickAndSongChangeAndLifecycle_DoNotReplaceOrClearTarget`; `QueueUndoServiceTests.Capture_ReplacesEarlierTarget_OneLevel` |
| REQ-QUEUE-38a | A Finish that is followed by a Move-to-end of Next 3 from the Ready-check (REQ-QUEUE-30) SHALL count as one undo unit: one Undo reverts both. | QueueService.Promotion.cs, QueueLiveViewModel.UpNext.cs / .ReadyCheck.cs | `QueueLiveViewModelReadyCheckTests.MoveToEndChosen_AfterFinish_CallsMoveToEndOfNext3AsyncWithExtendsPreviousTrue`; `QueueLiveViewModelReadyCheckTests.MoveToEndChosen_OpenedFromPromote_CallsMoveToEndOfNext3AsyncWithExtendsPreviousFalse`; `QueueServicePromotionTests.MoveToEndOfNext3Async_Default_CapturesMoveAsNewUnit`; `QueueServicePromotionTests.MoveToEndOfNext3Async_ExtendsPreviousTrue_CapturesMoveWithExtendsPreviousTrue`; `QueueUndoRoundTripTests.FinishThenMoveToEndOfNext3_ExtendsPreviousTrue_IsOneUndoUnit`; `QueueUndoServiceTests.FinishThenCancelReadyCheck_UndoRevertsOnlyFinish`; `QueueUndoServiceTests.MoveToEndOfNext3_ExtendsPreviousFalse_IsItsOwnUnit` |
| REQ-QUEUE-39 | WHEN the admin taps Undo, the system SHALL restore the exact queue state from before the last undoable action (positions, statuses, Ready flags, rounds, timestamps; fo... | Services/QueueUndoService.cs, QueueLiveViewModel.Undo.cs | `QueueLiveViewModelUndoTests.Undo_CallsUndoAsync_RefreshesSnapshot`; `QueueUndoRoundTripTests.UndoAbsentOfSinging_RestoresSingingAndPromotedBackToWaiting`; `QueueUndoRoundTripTests.UndoAdd_DeletesEntryClosesGap_PersonRemains`; `QueueUndoRoundTripTests.UndoAdd_ThenAddSamePerson_RoundReused`; `QueueUndoRoundTripTests.UndoFinish_RestoresSingingTimerAndDeletesAppendedEntry_AndRevertsPromotion`; `QueueUndoRoundTripTests.UndoMove_AfterSongChangeOnMovedEntry_KeepsNewSong`; `QueueUndoRoundTripTests.UndoMove_RestoresPositionsAndReady`; `QueueUndoRoundTripTests.UndoRemove_RestoresWaiting`; `QueueUndoServiceTests.UndoService_ResolvesScopedRepositoriesPerCall_NoCaptiveDependency` |
| REQ-QUEUE-39a | WHILE the event is Paused, Undo of a Finish or of an Absent of the Now Singing entry SHALL be rejected with "Resume the event first"; other undos SHALL be allowed. | Services/QueueUndoService.cs, QueueLiveViewModel.Undo.cs | `QueueLiveViewModelUndoTests.Undo_Paused_ShowsResumeTheEventFirst`; `QueueUndoServiceTests.UndoAbsentOfSinging_WhilePaused_Rejected`; `QueueUndoServiceTests.UndoFinish_WhilePaused_Rejected_ResumeTheEventFirst`; `QueueUndoServiceTests.UndoMove_WhilePaused_Allowed` |
| REQ-QUEUE-39b | WHEN the app is closed and reopened, the undo target SHALL be gone (Undo disabled); queue state is unaffected. | Services/QueueUndoService.cs, QueueLiveViewModel.Undo.cs | `QueueUndoServiceTests.NewServiceInstance_CanUndoFalse` |
| REQ-QUEUE-40 | WHEN the event becomes Finished, the system SHALL clear the undo target and hide the Undo control. | Services/EventService.cs (PauseAsync/ResumeAsync/FinishAsync), Services/QueueService*.cs, QueueLiveViewModel.Undo.cs | `QueueLiveViewModelUndoTests.Finished_AllMutatingControlsDisabled_IncludingUndo_UndoHidden`; `QueueUndoServiceTests.Clear_OnEventFinished_RemovesTarget` |
| REQ-QUEUE-41 | The live screen SHALL have one primary filled button in the bottom app bar, state-driven with distinct labels: "Start event" (event Created); "Finish" (someone singing... | Services/EventService.cs (StartAsync), QueueLiveViewModel.Primary.cs | `QueueLiveViewModelPrimaryButtonTests.PrimaryButton_StateDriven`; `QueueLiveViewModelPrimaryButtonTests.StartSingerOrNextSinger_NextNotReady_OpensReadyCheckInsteadOfPromoting` device 2026-12-21: PASS (primary button; label Finish while Paused, disabled) |
| REQ-QUEUE-42 | Swiping a Waiting row SHALL reveal two actions: Absent and Move to end. Absent on a Waiting row SHALL mark it Absent without creating a return entry and without promot... | QueueService.Ordering.cs, QueueLiveViewModel.UpNext.cs, UpNextDragBehavior.cs | `QueueLiveViewModelUpNextTests.Swipe_ExposesAbsentAndMoveToEnd`; `QueueServiceFinishAbsentTests.MarkAbsentAsync_WaitingRow_MarksAbsent_ReturnsNothingToPromote_NoPromotion`; `QueueServiceOrderingTests.MoveToEndAsync_MovesLast_ResetsReady` |
| REQ-QUEUE-42a | IF exactly one Waiting entry exists, THEN Move to end SHALL be a no-op with no change to any state and no undo target created. | QueueService.Ordering.cs, QueueLiveViewModel.UpNext.cs, UpNextDragBehavior.cs | `QueueLiveViewModelUpNextTests.MoveToEnd_SingleRow_DisabledOrNoOp`; `QueueServiceOrderingTests.MoveToEndAsync_SingleWaiting_NoOp_NoUndoCaptured` |
| REQ-QUEUE-43 | The system SHALL keep the screen awake while the live screen is open and the event is Started. | QueueService.Snapshot.cs, QueueLiveViewModel.cs, QueueLivePage.xaml | `QueueLiveViewModelTests.KeepScreenOn_TrueWhileStarted_FalseOtherwiseAndOnLeave` device 2026-12-21: UNVERIFIED |
| REQ-QUEUE-44 | Every tappable control on the live screen and performance view SHALL have a touch target of at least 48 x 48 dp. | QueuePerformanceViewModel.cs, QueuePerformancePage.xaml | no automated test (UI-only); device 2026-12-21: UNVERIFIED |
| REQ-QUEUE-45 | The Estimated completion SHALL be recomputed every 60 seconds while the live screen is open and the event is Started, and on every queue change (REQ-QUEUE-16). | Services/QueueEstimateService.cs | `QueueEstimateServiceTests.GetEstimate_RecomputedWithLaterNow_ReflectsRefresh`; `QueueLiveViewModelTests.EstimateTimer_Ticks60s_WhileStarted_Recomputes` |
| REQ-QUEUE-46 | Every confirmation and picker SHALL use `SfBottomSheet`; the feature SHALL NOT call `DisplayAlert`, `DisplayActionSheet` or `DisplayPromptAsync`. | Architecture test over MyVocaList/UI (SfBottomSheet by construction) | `NoNativeDialogsTests.NoDisplayAlertUsed` (also by construction) |
| REQ-QUEUE-47 | Transient feedback (for example "Already in the queue") SHALL be shown as inline text in the live screen's feedback line, replaced by a snackbar if task T-002 finds on... | QueueService.Snapshot.cs, QueueLiveViewModel.cs, QueueLivePage.xaml | `QueueLiveViewModelTests.FeedbackLine_ShowsTransientMessage` |
| REQ-QUEUE-48 | All business rules (promotion, rounds, ETA, undo, Ready-check branching) SHALL live in Services; ViewModels and pages SHALL only call them and render the returned resu... | Layering: Services hold all rules, ViewModels call and render | no automated test (structural rule; enforced by layering and the architecture gate tests, no AC-tagged test) |
| REQ-QUEUE-49 | Every `ContentPage` added SHALL declare `SafeAreaEdges="Container"` (`"All"` on pages with text input, including the event form page). | All new pages declare SafeAreaEdges (pre-commit check) | no automated test (structural; checked by the SafeAreaEdges pre-commit check, no AC-tagged test) |
| REQ-QUEUE-50 | Event mode SHALL be an enum `QueueMode { MechanicalKaraoke, Bandoke }` stored as a typed column, not a free string. | EventFormViewModel.cs, EventFormPage.xaml, Services/EventService.cs | `EventFormViewModelTests.Mode_IsRequiredTwoOptions`; `QueueManagementMigrationTests.M2_Up_OnDatabaseWithOldShapeRow_Applies`; `QueueModelConfigurationTests.Event_Mode_IsStoredAsInteger_DefaultMechanical` |
| REQ-QUEUE-51 | The venue of an event SHALL be protected: the `QueueManagementEvents` -> `Venues` foreign key SHALL be Restrict (never cascade), `Venue.Events` SHALL be the new `Event... | Infra/EntityEFConfig/*Queue*Configuration.cs, venue FK Restrict | `VenueQueueEventGuardTests.DirectDeleteOfVenueRow_WithQueueEvent_ThrowsForeignKeyViolation_EventsIntact`; `VenueQueueEventGuardTests.GetByIdsWithHasEventsAsync_VenueWithQueueEvent_ReturnsEventCountOne` |
| REQ-QUEUE-52 | IF a person has at least one queue entry, THEN `IPersonService.DeletePersonsAsync` SHALL reject deleting that person with a message naming the person ("<name> has queu... | Infra/Repository/QueueEntryRepository.cs (AnyForPersonAsync), Services PersonService delete guard | `PersonServiceQueueGuardTests.DeletePersonsAsync_NoQueueHistory_Deletes`; `PersonServiceQueueGuardTests.DeletePersonsAsync_PersonWithQueueEntry_FailsNamingPersonAndDeletesNobody`; `QueueEntryRepositoryTests.AnyForPersonAsync_PersonWithEntryInAnyStatus_ReturnsTrue`; `QueueEntryRepositoryTests.AnyForPersonAsync_PersonWithoutEntries_ReturnsFalse`; `QueueManagementMigrationTests.DirectDeleteOfPersonWithEntries_Fails_RowsIntact`; `QueueModelConfigurationTests.QueueEntry_PersonFk_IsRestrict` |
| REQ-QUEUE-53 | The database SHALL reject two entries of the same person in the same event with the same round (unique index on `EventId`, `PersonId`, `Round`). | Infra/EntityEFConfig/*Queue*Configuration.cs, venue FK Restrict | `QueueManagementMigrationTests.DuplicatePersonEventRound_IsRejected_ByUniqueIndex`; `QueueModelConfigurationTests.QueueEntry_HasUniqueIndexOnEventPersonRound` |
| REQ-QUEUE-54 | WHEN the performance view needs the video of a song that has several `SongKaraokeUrls` rows, the system SHALL pick the row with the latest `LastUsedAt` (rows never use... | QueuePerformanceViewModel.cs, QueuePerformancePage.xaml | `QueueEntryRepositoryTests.PickVideoIdAsync_DoesNotWrite_PlayCountOrLastUsedAt`; `QueueEntryRepositoryTests.PickVideoIdAsync_LatestLastUsedWins_NeverUsedLast_ThenPlayCount_ThenAddedAt`; `QueuePerformanceViewModelTests.Mechanical_SongWithVideo_NavigatesToYouTubePlayerWithVideoIdFromPick`; `QueuePerformanceViewModelTests.QueueNeverUpdatesPlayCount` |
| REQ-QUEUE-55 | Queue entries SHALL be the record of a person's participation: Done = participated, Absent = absent. The system SHALL NOT delete entries except by Undo of an Add (REQ-... | Infra/Repository/QueueEntryRepository.cs (AnyForPersonAsync), Services PersonService delete guard | `PersonServiceQueueGuardTests.DeletePersonsAsync_DoesNotIncrementParticipationsers`; `QueueUndoRoundTripTests.UndoAdd_DeletesEntryClosesGap_PersonRemains` |
| REQ-QUEUE-56 | No foreign key touching `QueueManagementEvents` or `QueueEntries` SHALL cascade a delete: `QueueEntries` -> `QueueManagementEvents`, `QueueManagementEvents` -> `Venues... | Infra/EntityEFConfig/*Queue*Configuration.cs, venue FK Restrict | `QueueManagementMigrationTests.DirectDeleteOfEventWithEntries_Fails_RowsIntact`; `QueueModelConfigurationTests.QueueEntry_EventFk_IsRestrict`; `QueueModelConfigurationTests.QueueEntry_SongFk_IsSetNull`; `VenueQueueEventGuardTests.LegacyTables_AreDropped` |

**Summary:** 75 of 78 ACs carry at least one AC-tagged test. Without an automated test: REQ-QUEUE-44, REQ-QUEUE-48, REQ-QUEUE-49. Device pass 2026-12-21 (section 4/6): manual rows PASS except REQ-QUEUE-43 and 44, which stay UNVERIFIED (as does the performance screen Finish). REQ-QUEUE-46 is covered by `NoNativeDialogsTests` and by construction.

## 3. Open items, assumptions and deviations

| # | Item | Severity |
|---|------|----------|
| 1 | Duplicate `EventInput` record in `Domain/ReadModels/EventInput.cs` and `Domain/ServicesInterfaces/IEventService.cs`. | Follow-up |
| 2 | `EventFormViewModel` maps service messages to fields by message prefix (fragile; a field enum on the result would fix it). | Follow-up |
| 3 | FIXED 2026-12-20 (12e860e2): editing the venue text after a pick clears `VenueId`. Unverified on a device: assumes `AutocompleteField` writes the picked name back unchanged. Device 2026-12-21: venue pick and save work. | Minor |
| 4 | FIXED 2026-12-20 (4f113df9, 4aab023f): `QueueEntryView.PausedSeconds` added; performance screen and Now Singing card exclude paused time, freeze while paused, tick every second while running. The performance screen's new timer label is unverified on a device. Device 2026-12-21: performance timer ticks and Pause/Resume freeze verified. | Minor |
| 5 | `QueueService` has an optional `IQueueEstimateService? estimateService = null` fallback. | Info |
| 6 | `EventService` has unused repository constructor parameters added to satisfy the architecture gate. | Info |
| 7 | `QueueService*.cs` and `QueueUndoService.cs` are allow-listed in `UnitOfWorkReadScopeTests` (Helder's allow-list decision; registry row in `.claude/exception-registry.md`). | Info |
| 8 | Migration deviation: one combined migration `20261220011012_RetireLegacyEventAndRestrictVenueFk` instead of M1+M2. | Info |
| 9 | T-041b uses per-row icon buttons instead of an overflow menu (`CrudListView` is governed and cannot hide menu entries per row), reuses the base delete confirmation instead of a dedicated delete-event sheet, and the row layout differs from the prototype (status text, no venue name). OBSOLETE 2026-12-20: replaced by the shared CRUD overflow menu (see 13); device-verified 2026-12-21. | Minor |
| 10 | `QueueViewModel` Edit entry uses `EditEventAsync`. | Info |
| 11 | T-047a: the spec has no pinned row, so `e.Cancel` is only exercised at ViewModel level; cross-list drag (Up Next to Later) is unsupported; `UpdateSource` is not set (the ViewModel refreshes after a drop). OBSOLETE for cross-list drag: one Waiting list now (see 13); persisted after reopening on device. | Minor |
| 12 | The Up Next Next-3 row styling and the sheet hosting layout (sheets as Grid siblings) are unverified on a device. Device-verified 2026-12-21 (Next 3 rows now SecondaryContainer; colour call open, see 25). | Follow-up |
| 13 | T-048 REQ-QUEUE-27a: RESOLVED 2026-12-20 (Helder): the sheet closes and the message shows in the feedback line (commit `03ee2a25`). Rebuild Test decisions also shipped: row overflow menu `2e60fe0d` (edit/delete greyed, not hidden, when not allowed; `CrudListViewModelBase` got virtual `CanEditItem`/`CanDeleteItem`/`EditFromMenuAsync`), single draggable Waiting list `f3793d80`. Device-unverified. Device-verified 2026-12-21. | FIXED |
| 14 | `QueuePerformanceViewModel` and `SongPickerSheetViewModel` inject repositories directly (precedent: `SongFormViewModel`). | Info |
| 15 | The video opens on demand through `OpenVideoCommand`, not automatically on load (check REQ-QUEUE-17 wording). Spec decision 2026-12-20 (Helder): on-demand video; device shows No video when none. | Follow-up |
| 16 | FIXED 2026-12-20 (09ac173c): the feedback line clears after 4 s (private constant; the spec gives no duration, decision to record). Callback runs on a thread-pool thread: unverified on a device. Device-verified 2026-12-21 (clears after about 4 s). | Minor |
| 17 | FIXED 2026-12-20 (12e860e2): test added; behavior was already correct. | Minor |
| 18 | A flaky pre-commit failure was seen once for T-052 (suspected `LoadingHoldShimmerTests.Search_EmptyStateShowsOnlyAfterTheSearchAppliesNoRows`). | Follow-up |
| 19 | FIXED 2026-12-20 (12e860e2): test added (real SQLite); the service already refused correctly. | Follow-up |
| 20 | `dotnet build MyVocaList.sln` hits a stack overflow; build the Tests project instead. | Info |
| 21 | The prototype's "Next singer" button is covered by the T-051 primary button, and the undo bar by T-052's Undo button. | Info |
| 22 | T-001 drag verdict is a partial pass (Cancel on pinned rows and `UpdateSource` timing unverified). | Minor |
| 23 | Add singer sheet "Add <name>" button is still clipped by the keyboard (ScrollView added, not enough; the sheet must expand with the keyboard). | Minor |
| 24 | GlobalExceptionHandler lets unexpected exceptions end the app (Helder decision pending). | Follow-up |
| 25 | The violet Next 3 colour is a style call for Helder. | Info |
| 26 | Delete is greyed, not hidden, when not allowed: small deviation from REQ-QUEUE-04d "hidden". | Minor |
| 27 | This task-log is over the 300-line cap; rotation pending item close. | Info |
| 28 | Rebuild Test (fresh-session regeneration) not yet run by Helder: T-060 stays unticked and the feature status stays In Progress. | Follow-up |


## 4. Emulator verification

Status 2026-12-21: device pass DONE on a new 4 GB emulator (emulator-5556, API 36). Attempts 1-4 below (2026-12-20, old 2 GB AVD) are kept as history.

**PASS on device:** REQ-QUEUE-01 (flyout Queue list), 02 (Add event form renders and saves a valid event), 02a (Edit enabled only for Created; greyed once Started), 04d (row overflow menu + checkbox; Delete greyed when entries exist or not Created), 06 (Start event), 07 (Pause/Resume freezes timers, pause excluded), 08 (End event sheet -> Finished), 09/10 (Finished: drag, Ready tap, swipes inert, Add singer/Undo hidden), 11 (Elapsed header ticks), 16/17 (performance screen opens from the Now Singing card, timer ticks, No video, Absent works), 17b (top app bar overflow: Pause/Resume/End event, absent while Created), 22/28 (promote + timer), 27a/47 (duplicate add closes sheet, Already in the queue clears after about 4 s), 29/30 (Ready toggle; Ready-check sheet Cancel and Move to end), 31/52 (Finish appends, Undo restores), 32 (single Waiting list, drag across Next 3 / Later persisted after reopening; Done row and Now Singing card not draggable), 41 (primary button; label Finish while Paused, disabled).

**UNVERIFIED:** REQ-QUEUE-43/44 and any row not named above; the performance screen own Finish; the Edit form for a Started event is greyed, so unreachable.

- Attempt 1: aborted, host disk full (build error, not an app defect). Freed by deleting `obj`/`bin` of merged, clean worktrees.
- Attempt 2: REQ-QUEUE-01 PASS (partial: flyout entry "Queue" opens the list, empty state shown; a populated list was not seen). REQ-QUEUE-02 FAIL: tapping Add event crashed the app (BUG-106, `NullReferenceException` while loading `EventFormPage.xaml`: `SfSegmentedControl.ItemsSource` applied before the control had a Parent).
- BUG-106 fix (commit e581de97): form opens with no crash and no FTL/NullReference/XamlParse lines in logcat. Observed: the controls appear in the accessibility tree. NOT verified: the form body looked flat grey in two screenshots (rendering delay or a second defect, undetermined); saving an event, the list row and the live page were not reached.
- Attempt 3: aborted by the 2-attempt limit. The app was killed by the system before showing any page (`ANR ... failed to complete startup` after about 30 s, twice); no managed exception. The emulator was memory-starved (about 2 GB RAM, 741 MB swap in use, kernel CPU above 90%), so this is probably the emulator and not the app, but that is not confirmed.

- Attempt 4 (orchestrator, after Helder said resume): one launch on the unchanged emulator; no process for com.myvocalist within 90 s, screen showed the Google app splash, load average about 9, 1.2 GB available of 2 GB. Failed; stopped per the abort-and-warn rule.

- Decision 2026-12-20 (Helder, typed): skip the emulator pass for now. The manual rows (REQ-QUEUE-16, 41, 43, 44 and the render checks of 12/13/14/17) stay UNVERIFIED; they are not claimed as passed. T-060 is closed on the automated evidence only once the Rebuild Test is recorded.

Next step (needs Helder): cold-boot the emulator or give the AVD at least 4 GB RAM, then re-run only the drive phase; the APK is already built. Open observations: cold start of 40-60 s and an ANR dialog on first launch on this emulator; CS0108 warnings (`AddSingerSheet.Close()` and `ReadyCheckSheet.Close()` hide `SfBottomSheet.Close()`); no regression test exists for BUG-106 (manual E2E: Queue, Add event, form opens).

## 6. Device pass and bug fixes (2026-12-20/21)

Bugs found on the device and fixed; all nine are closed (status Fixed, 2026-12). Commit subjects are in `git log` (fix: [component] - symptom).

| Bug | Symptom and fix |
|-----|-----------------|
| BUG-106 | Add event body blank: two Dialog-mode SfDateTimePickers in the page root Grid painted over the form; wrapped in a zero-height Grid. |
| BUG-107 | Save without a venue threw; `ValidateAsync` now returns "Select a venue". |
| BUG-108 | Start event crash: nested transaction in `StartIfNoneRunningAsync`; now one atomic `ExecuteUpdateAsync`; real-stack integration tests added. |
| BUG-109 | Waiting rows not drawn: height bound to `Waiting.Count`, now `WaitingCount`. |
| BUG-110 | Reopen crash: SfCheckBox xmlns wrong (namespace `Syncfusion.Maui.Buttons`); `Command` property replaced by a tap gesture. |
| BUG-111 | Elapsed header did not tick. |
| BUG-112 | Now Singing card `OpenCommand` was an empty stub. |
| BUG-113 | Pause/Resume/End moved to the top app bar secondary toolbar items. |
| BUG-114 | Finished event allowed drag/Ready/swipes. |

Spec decisions by Helder, 2026-12-20, shipped: drag across Next 3 / Later via ONE Waiting list (no Later expander); 27a sheet closes; on-demand video; row actions via the shared CRUD overflow menu (Edit/Delete greyed, not hidden, when not allowed - a small deviation from REQ-QUEUE-04d "hidden"; `CrudListViewModelBase` got virtual `CanEditItem`/`CanDeleteItem`/`EditFromMenuAsync`); 4 s feedback line.

Minor fixes shipped (commit-message-only): 1-based row numbers, Paused primary label, Queue list title, Edit Event title, default Start/End, End error clearing, single back arrow on the performance screen, Next 3 rows use SecondaryContainer.

## 7. 2026-12-21 autonomous pass (MD3 bottom bar, keyboard, Paused)

Status: To Review (T-060 stays open until Helder runs the fresh-session Rebuild Test).

### Changed files
- `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml` (MD3 bottom app bar, extended FAB, `SafeAreaEdges="All"`), three new icons in `MyVocaList/Resources/Images/`.
- `MyVocaList/UI/Components/Sheets/AddSingerSheet.xaml` (actions above the field).
- `QueueLiveViewModel.NowSinging.cs`, `QueuePerformanceViewModel.cs` (Finish/Absent disabled while Paused) plus 2 regression tests (RED seen, then GREEN).
- Docs: `requirements.md` REQ-QUEUE-04d, `design.md` section 4-7, `spec-changelog.md`, `tasks.md` T-060 note, `README.md`.

### Verification evidence
- Suite on develop: 2,779 passed, 0 failed. Android build exit 0.
- Device (emulator-5556, API 36): bar and FAB render and tint correctly; FAB flow Start event > Start singer > Finish > Next singer; FAB disabled style while Paused; Undo; Finished state. Logcat: no FATAL/XamlParse/NullReference.
- UNVERIFIED: Add singer with a docked keyboard (emulator showed a floating IME), Paused behaviour on device, REQ-QUEUE-43/44, performance-screen Finish, last Waiting row vs bar with a long list.
- Known cosmetic: FAB shows the play icon for every label.

### 2026-12-21 final device pass
PASS: docked keyboard (no-match name; error text now above the field), Paused state on live + performance screens, performance-screen Finish, REQ-QUEUE-43 (KEEP_SCREEN_ON + wake lock), long list (last Waiting row clear of the bar). Accepted: the suggestion popup covers Cancel while open (governed AutocompleteField). PARTIAL: REQ-QUEUE-44 (FAB and on-stage buttons >= 48 dp; Add singer hit area >= ~130 px; others not measurable). Suite on develop: 2,779 passed, 0 failed. Rebuild Test: static only.

### REQ-QUEUE-44 static audit (2026-12-21)
Audit of every interactive control in the queue pages and sheets found 12 under 48 dp (shared button style is 40 dp high; swipe buttons 40; Next-row song label tap area). Fixed with local overrides (48 dp buttons, 56 dp swipe buttons, 48 dp tap container); global styles untouched. NOT re-checked on device. Open: venue field 24 dp icons and suggestion row height (AutocompleteField, governed; registered under autocomplete-component).

### 2026-12-21 REQ-QUEUE-44 device recheck: aborted, UNVERIFIED

- Fresh boot of `queue_4gb_api36`, Debug build installed. System UI showed an ANR right after boot.
- Opening Queue from the drawer gave an app ANR: input dispatching timed out after 5 s on the first tap, with CPU load 2.47 at the time. The Queue page did render.
- Bounds hit (2 failed attempts), so the check stopped and the emulator was shut down. The REQ-44 local fixes remain **UNVERIFIED on device**.
- Open question for Helder: an overloaded emulator plus a cold Debug JIT, or real UI-thread work on the first Queue navigation? Re-check on the physical phone or a Release build.

## 8. 2026-12-21 Rebuild Test #2 and fixes T-061..T-063

Status: To Review.

### Rebuild Test #2 result
Fresh-session rebuild from the spec found 13 divergences (A-M), above the 4+ threshold, so the spec was revised (ef0f30d2):
- Code gaps became T-061 (A, E), T-062 (C) and T-063 (D).
- Spec-only fixes: B, F, G, H, I, K and L.
- M was already correct.
- J (Add offer only on zero matches, so "Ana" vs "Ana Souza" offers no Add) is accepted as a limitation: an exact-match check would need C#-side normalization, which the constraints registry forbids.

### Changed files
- T-061 (d07f0d6b): `Services/QueueService.Promotion.cs` (`PromoteNextAsync` clears undo on Promoted), `MyVocaList/UI/ViewModels/QueueLiveViewModel.EndEvent.cs` (clear after a successful End event), tests in `QueueServicePromotionTests.cs`, `QueueLiveViewModelEndEventTests.cs`, `Tests/Integration/UnitOfWork/QueueUndoRoundTripTests.cs`.
- T-062 (c6dcaeb7): `QueuePerformanceViewModel.cs` (NeedsReadyDecision navigates back with `readyCandidate` + `readyAfterFinish`), `QueueLiveViewModel.cs`, `QueueLiveViewModel.ReadyCheck.cs` (opens the sheet once after `LoadAsync`), tests in `QueuePerformanceViewModelTests.cs`, `QueueLiveViewModelReadyCheckTests.cs`.
- T-063 (42aacc45): `QueueLivePage.xaml` (Remove swipe button, 96x56 dp, Error colour), `QueueLiveViewModel.UpNext.cs` (`RemoveRowCommand`), tests in `QueueLiveViewModelUpNextTests.cs`.

### AC traceability
| AC | Criterion | Implementation | Test |
|----|-----------|----------------|------|
| REQ-QUEUE-38 | Manual promotion clears the undo target | `QueueService.PromoteNextAsync` | `QueueServicePromotionTests` (Promoted clears; NeedsReadyDecision does not); `QueueUndoRoundTripTests` (Add > Promote > Undo refused, Singing entry kept) |
| REQ-QUEUE-40 | Ending the event clears undo | `QueueLiveViewModel.ConfirmEndEventAsync` | `QueueLiveViewModelEndEventTests` (success clears; refusal does not) |
| REQ-QUEUE-17c | Ready decision from the performance view opens the sheet on the live screen | `QueuePerformanceViewModel.RunPromotionAsync`, `QueueLiveViewModel` query properties | `QueuePerformanceViewModelTests`, `QueueLiveViewModelReadyCheckTests` (theories, True/False flag) |
| REQ-QUEUE-20 | Remove a Waiting entry from the live screen | `QueueLiveViewModel.RemoveRowAsync`, swipe button | `QueueLiveViewModelUpNextTests` (2 tests) |

### Verification evidence
- Develop after the three merges: 2,790 passed, 0 failed. Android build: 0 errors, with SDK 10.0.116 pinned through a temporary global.json (not committed).
- T-061: RED seen (3 of 29 failed before the fix). T-062 and T-063: tests written alongside the code, RED not seen.
- UNVERIFIED on device: the Remove swipe, and whether Shell applies the T-062 query values before `OnAppearing` runs `LoadAsync`.
- Environment: SDK 11.0.100 is installed and no global.json pins the SDK; under SDK 11 the Android compile fails (CS0108 `AddSingerSheet.Close()` hides `SfBottomSheet.Close()`; CS0618 `SemanticExtensions` obsolete in `Menu.xaml.cs`). Decision pending with Helder.

### Device checks on the S23 (2026-12-22)
Debug build 0.3.0-alpha.0.352, run over the USB cable. Full detail: `Docs/DevEnv/device-debug-log.md`.
- T-061: PASS. After a manual start, Undo is disabled and the singer stays on stage.
- T-062: PASS, for both Finish and Absent. The live screen reopens the Ready-check sheet, so Shell applies the query values before `LoadAsync`.
- T-063: FAIL (layout). Remove works, but the swipe panel clips the button to 4 dp.
- REQ-QUEUE-44: FAIL. Remove is 4×56 dp, the Ready checkbox 48×40, the overflow 40×48 and the group expanders 40×22.
- Up Next rows render solid purple (visual bug).
- First open: about 2.6 s main-thread block, no ANR. Helder accepted about 4 s earlier.

### T-064 (2026-12-22): device-check layout fixes
- Changed files: `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml`. Commit 6fa5d626 set `SwipeOffset="312"`, made the Ready `SfCheckBox` 48×48 and gave the expander header labels `MinimumHeightRequest="48"`. Commit 15495700 restored the `SecondaryContainer` row fill: that fill is REQ-QUEUE-13's highlight for positions 1–3, not a bug, so the earlier "purple rows" finding was wrong.
- Verification:
  - Android build: 0 errors.
  - Tests: 2,790 passed. The first pre-commit run failed once and passed on retry; the failing test was not identified.
  - S23 build 0.3.0-alpha.0.354, re-checked over the USB cable: Absent, Remove and Move to end are 96, 96 and 120 × 56 dp, all visible; the checkbox is 48×48; the headers are 48 dp tall.
- Still open:
  - The "More options" toolbar button is 40×48. It is the platform toolbar's own button, so a fix needs the shared toolbar style or `SmallAppBar`, a governed change awaiting Helder.
  - The expander chevron is 40 dp wide inside a 48 dp header.
- Level C, UI-only; no automated test.

## 9. 2027-01-02 critical findings of the Q2 review (BUG-116, BUG-119, BUG-120)

**Status:** To Review
**Completed:** 2027-01-02

### Changed files
- c6971c22 BUG-119
  - `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml.cs`
  - `MyVocaList/UI/ViewModels/QueueLiveViewModel.Sheets.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelSheetsTests.cs`
- d25c760e BUG-116
  - `MyVocaList/UI/Components/Sheets/AddSingerSheet.xaml`
- 2eeaa4a2 and abafff61 BUG-120
  - `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml`

### AC traceability

| AC | Criterion | Implementation | Test |
|----|-----------|----------------|------|
| REQ-QUEUE-17d | Back closes the open sheet and stays; with no sheet it leaves | `QueueLiveViewModel.HandleBack`, `QueueLivePage.OnBackButtonPressed` | `QueueLiveViewModelSheetsTests.HandleBack_*` (5 tests) |
| REQ-QUEUE-29 | Ready `SfCheckBox` on Next 1 | `QueueLivePage.xaml`, `NextRowTemplate` | Level C, markup only: device check below |
| REQ-ACF-29 (BUG-116) | `IsPickLockEnabled="False"` keeps the field open for typing | `AddSingerSheet.xaml` | Level C, markup only: device check below |

### Verification evidence
- BUG-119: RED seen with a stub (4 failed), then green.
- Full suite on the branch with develop merged in: 2,812 passed, 0 failed. Android build: 0 errors.
- Checked on an emulator (Pixel 5, API 36), because the S23 was locked. Builds 0.3.0-alpha.0.379 and, for the last Ready check, 0.3.0-alpha.0.381:
  - BUG-119: PASS. Back closed Add singer, Choose a song, Ready-check and End event, and the live screen stayed. With no sheet open, Back left the screen.
  - BUG-116: PASS. After picking a stored singer, the reopened sheet took "bruno" letter by letter.
  - BUG-120: PASS. Box and label measure 4.54:1 against the row. A tap toggles the box. The accessibility tree has one item, "Ready, Not Ticked / Ticked, Check box".
- The first version of BUG-120 gave the box two accessibility items: `SfCheckBox` announces its own text and state, and `AutomationProperties.ExcludedWithChildren` does not hide it. abafff61 removed our own description.
- Passed on the S23 later the same day (build 0.3.0-alpha.0.381). UNVERIFIED: speech with TalkBack switched on.

## 10. 2027-01-02 findings 2, 4 and 16 of the Q2 review, main button of Q1 (T-065..T-068)

**Status:** To Review
**Completed:** 2027-01-02

### Changed files
- 1c219263 T-065
  - `Domain/ServicesInterfaces/IQueueService.cs`
  - `Services/QueueService.Promotion.cs`
  - `Tests/Integration/UnitOfWork/QueueUndoRoundTripTests.cs`
  - `Tests/Unit/Services/QueueServicePromotionTests.cs`
- cfe29333 T-066
  - `MyVocaList/UI/Components/Sheets/ReadyCheckSheet.xaml`
  - `MyVocaList/UI/Components/Sheets/ReadyCheckSheet.xaml.cs`
  - `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml`
  - `MyVocaList/UI/ViewModels/QueueLiveViewModel.NowSinging.cs`
  - `MyVocaList/UI/ViewModels/QueueLiveViewModel.Primary.cs`
  - `MyVocaList/UI/ViewModels/QueueLiveViewModel.ReadyCheck.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelReadyCheckTests.cs`
- 7d5abf71 T-068
  - `MyVocaList/UI/Components/Sheets/AddSingerSheet.xaml`
  - `MyVocaList/UI/Components/Sheets/AddSingerSheet.xaml.cs`
  - `MyVocaList/UI/Components/Sheets/SongPickerSheet.xaml`
  - `MyVocaList/UI/Components/Sheets/SongPickerSheet.xaml.cs`
- ad211737 T-067
  - `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml`
  - `MyVocaList/UI/ViewModels/QueueLiveViewModel.Primary.cs`
  - `Tests/Unit/ViewModels/QueueLiveViewModelPrimaryButtonTests.cs`
- 8ce7beb5 two defects found on the S23
  - `MyVocaList/UI/Components/Sheets/AddSingerSheet.xaml`
  - `MyVocaList/UI/Pages/Queue/QueueLivePage.xaml`

### AC traceability

| AC | Criterion | Implementation | Test |
|----|-----------|----------------|------|
| REQ-QUEUE-30 | The sheet names the singer: Start, Move, Cancel; the move label follows the queue length | `QueueLiveViewModel.ReadyCheck.cs`, `ReadyCheckSheet.xaml` | `QueueLiveViewModelReadyCheckTests` |
| REQ-QUEUE-30c | Start marks Ready and promotes in one operation, or changes nothing | `QueueService.StartNotReadyAsync` | `QueueServicePromotionTests` |
| REQ-QUEUE-38b | One Undo reverts the finish and the start | `QueueService.StartNotReadyAsync` | `QueueServicePromotionTests`, `QueueUndoRoundTripTests`, `QueueLiveViewModelReadyCheckTests` |
| REQ-QUEUE-17b, 41 | Main button resumes while Paused; icon and label match the state | `QueueLiveViewModel.Primary.cs`, `QueueLivePage.xaml` | `QueueLiveViewModelPrimaryButtonTests` |
| REQ-QUEUE-25, 34 | Suggestions and song results have room below the field | `AddSingerSheet.xaml`, `SongPickerSheet.xaml` | Level C, markup only: device check below |

### Verification evidence
- RED seen before each change: T-065 13 failed, T-066 19 failed, T-067 9 failed; all green after.
- Full suite with develop merged in: 1,825 passed, 0 failed. Android build: 0 errors.
- S23, debug build 0.3.0-alpha.0.393, event QA_Event:
  - Ready-check: PASS. "Start QA Cy now" started QA Cy. Move to 3rd twice brought the next singers up by name. A long name ends in an ellipsis.
  - Undo: PASS. After Finish, two moves and a start, one Undo brought back the singer, the timer and the order.
  - Main button: PASS. Next singer, Finish and Resume each show their own icon; Resume resumed the event.
  - Add singer with three matches: PASS. The menu opens below the field; title and Cancel stay visible.
  - Choose a song with the keyboard open: PASS. Three results fit above it. "No song" and Cancel are behind the keyboard until it closes.
  - Found and fixed in 8ce7beb5: a long name was cut off in the Add button with no ellipsis; the main button was three items in the accessibility tree, now one.
- No crash in the crash log.
- UNVERIFIED: speech with TalkBack; "Move to end" and the hidden move button on a device (covered by unit tests).

### Still open from the review
- The keyboard stays open after adding a singer by typed name, as it does after picking a song.
- On the first Up Next row, a name that wraps to two lines cuts off the song line below it.
