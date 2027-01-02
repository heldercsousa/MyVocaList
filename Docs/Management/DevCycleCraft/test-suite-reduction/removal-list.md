# Removal list

From the audit of 2027-01-01. Areas A to D match the table in `README.md`.

**How to read it**
- `- x` deletes the named tests. The name after `⇒` is the test that still proves the behaviour.
- `- m` merges the named tests into the one after `→`.
- `!` marks a delete with no equal survivor.
- Some names exist in several files. The heading, or the file in brackets, says which one is meant.
- Reasons: **D1** duplicate, **D2** tied to implementation, **D3** trivial or framework, **D4** wrong layer, **D5** history or unused code, **D6** over-engineered.

## A. Song and list view models, unit of work

#### SongFormViewModelTests
- x TitleOptionSource_LocalHit_SupportingTextIsArtistAndLibraryMarker, TitleOptionSource_RemoteHit_SupportingTextIsArtistAndMusicBrainz ⇒ merged TitleOption_SupportingAndTrailingText (D1)
- x TitleOptionSource_StatusUnavailable_SetsUnavailableNote ⇒ TitleOptionSource_RemoteSucceedsAfterFailure_ClearsTitleSupportingText (D1)
- x TitleOptionSource_StatusOffline_SetsOfflineNote ⇒ TitleOptionSource_OfflineThenOk_ClearsNote (D1)
- x TitleOptionSource_SetsNoteThroughUiThreadHelper (D6)
- x ClearTitle_EmptiesNote ⇒ SongTitle_EmptiedByTyping_ClearsTitleSupportingText (D1)
- x ClearTitle_AfterRemotePickThenLocalPick_StillNavigates, SelectTitle_LocalOptionNoOtherInput_NavigatesToEditForm ⇒ SelectTitle_LocalOptionWithOtherInput_StillNavigates (D1)
- x ArtistOptionSource_ReturnsLocalArtistsOnly_NoRemoteCall ⇒ SearchArtistsCoreAsync_ReturnsCurrentQueryResultsDirectly (D1)
- x SaveCommand_AfterRemotePick_SendsPickedExternalIdentity ⇒ TitleReleased_TextUnchanged_SaveKeepsTheDeezerIdentityAndImage (D1)
- x SaveCommand_NewSong_WritesOnlyThroughSaveFromForm (D2)
- x SaveCommand_NewSongNoDecision_CallsSaveFromFormInAddMode ⇒ SaveCommand_TypedArtist_SendsTrimmedNameWithoutArtistId (D1)
- x SaveCommand_FailedArtist_ShowsServiceMessageOnArtistField ⇒ SaveCommand_BlankArtist_PassesToServiceAndShowsItsArtistError (D1)
- x SaveCommand_ExactSongChoice_OpensResolutionSheetAsExactDuplicate ⇒ SaveCommand_ExactDuplicate_SheetStateIsExactWithTheMatchAsOpenExistingOnly (D1)
- x UseExistingArtistCommand_ReInvokesSaveWithUseExistingDecision, ConfirmSaveAsNewSongCommand_NearDuplicate_ReInvokesSaveWithSaveAsNewSongDecision ⇒ Decisions_PersistAcrossReinvocations_WithinOneSaveAttempt (D1; move the "sheet closes" check)
- x SongFormViewModel_HasNoVersionFeaturedArtistsOrSaveAsNewVersionMembers (D5)
- x ArtistBlurredWithoutSelection_EmptyText_NoErrorNoLock ⇒ ArtistBlurredWithoutSelection_NoPriorSelection_RetainsTextAndSetsNoError (D1)
- x IsArtistDropDownOpen_NoProgrammaticSet_DefaultsFalse, ApplyPendingSharedLink_NothingPending_DoesNothing, EditMode_TitleIsNotPickLocked_ForApiAndManualSongs, EditMode_EditingTitle_QueriesNoTitleSearch (D3)
- x AddFromPasteAsync_NewSongMode_BuffersUrlNoError ⇒ AddFromPasteAsync_NewSongMode_DuplicateUrl_ShowsError (D1)
- x AddFromPasteAsync_NewSongMode_TwoUrls_BothBuffered ⇒ PickedVideos_WhileTheFormIsCovered_AreAllPending (D1)
- x PasteInvalidLink_ShowsErrorAndStoresNothing ⇒ AddFromPasteAsync_NewSongMode_InvalidUrl_ShowsParseError (D1; move the message check)
- x OnAppearing_PendingSharedLink_AttachesToSong ⇒ SharedLink_EditMode_ShowsPendingRowAndMarksFormUnsaved (D1)
- x LoadSongForEdit_ExistingSong_HydratesTitleAndLyrics ⇒ merged SaveAsync_EditMode_AfterHydration_SendsAllStoredFields (D1; BUG-024, only after that merge)
- x LoadSongForEdit_ApiImportedSong_LocksArtistField ⇒ LoadSongForEdit_ExistingSong_HydratesArtistAsLocked (D1)
- x SaveAsync_EditMode_ArtistChanged_SendsNewArtistIdToService ⇒ EditMode_ArtistReleasedThenOtherArtistPicked_SendsTheNewArtistId (D1)
- x ValidateTitleCommand_PristineField_DoesNotSetError ⇒ OnSongTitleChanged_DuringHydration_DoesNotDirtyOrValidateOnBlur (D1)
- x ValidateTitleCommand_DirtyInvalidField_SetsError, ValidateTitleCommand_DirtyValidField_NoError ⇒ OnSongTitleChanged_WhileInError_ClearsErrorWhenValid (D1)
- x EditMode_DeezerSong_SaveSendsTheLoadedTitleAndKeepsIdentity ⇒ EditMode_DeezerSong_TitleTextChangeKeepsTheArtistFrozenAndSavesTheLoadedTitle (D1; move the identity check)
- x EditMode_Hydration_ShowsStoredTitle_AndQueriesNoTitleSearch ⇒ merged SaveAsync_EditMode_AfterHydration_SendsAllStoredFields (D1)
- m RemotePick_ClosesDropdowns + ClearArtist_ClosesDropdown + SelectArtist_ExistingSuggestion_ClosesDropdown + InitializeArtistField_WithArtistId_ClosesDropdown + ArtistBlurredWithoutSelection_RestoresPriorSelection_ClosesDropdown → ProgrammaticArtistChange_ClosesDropdown
- m SelectTitle_RemoteOptionArtistNotLocal_* → SelectTitle_RemoteOption_FillsTitle* (drop the never-called checks)
- m RemoveUrlAsync_ValidUrl_CommitsDeleteBeforeSnackbar → RemoveUrlAsync_*_UndoTapped_ReAddsUrlToList (fix it: today it passes even if nothing is removed)
- m SavedOutcome_ShowsSuccessSnackbar + SavedOutcome_NavigatesBack → SavedOutcome_ShowsSnackbarAndNavigatesBack
- m ArtistChoiceNeeded_OpensArtistSheet* + ArtistChoiceNeeded_ExposesOutcomeTypedName* → ArtistChoiceNeeded_OpensSheetWithTypedName
- m FuzzySongChoice_* + SaveCommand_ExactDuplicate_SheetState* → SongChoice_OpensTheMatchingSheet
- m DismissArtistMatchSheet* + DismissResolutionSheet* → DismissSheet_KeepsTheForm
- m UserEdit_ClearsArtistDecision + UserEdit_ClearsSongDecision → UserEdit_ClearsHeldDecisions
- m InitializeArtistField_WithArtistId_SetsSearchTextAndSelectedId → InitializeArtistField_EditModeHydration_*
- m SaveAsync_EditMode_SendsSongIdAndHydratedTitleAndLyrics + SaveAsync_EditMode_AfterHydration_PreservesArtistLink → SaveAsync_EditMode_AfterHydration_SendsAllStoredFields (BUG-024, BUG-055; do not overwrite the loaded artist by hand)
- m EditMode_TitleSearchIsDisabled_* + AddMode_TitleSearchIsEnabled → TitleSearch_EnabledOnlyInAddMode

#### SongFormViewModelFrozenArtistTests
- x EditMode_DeezerSong_ArtistIsFrozen ⇒ EditMode_DeezerSong_TitleTextChangeKeepsTheArtistFrozenAndSavesTheLoadedTitle (D1)
- x AddMode_NoPick_ArtistIsEditable (D3)
- x EditMode_LocalOnlySong_ArtistIsEditable ⇒ EditMode_LocalOnlySongAfterLoad_ArtistBecomesEditableAndNotifies (D1)
- x NewDeezerPick_AfterRelease_FreezesAgain ⇒ FrozenState_MatchesWhetherSaveSendsTheIdentity (D1)
- m DeezerPick_ArtistIsFrozen + ClearTitle_AfterDeezerPick_Releases* + TitleTextChanged_AfterDeezerPick_Releases* → FrozenState_MatchesWhetherSaveSendsTheIdentity (add an explicit expected value)
- m EditMode_DeezerSong_SaveSendsTheStoredArtistIdAndNoText → EditMode_DeezerSong_TitleTextChangeKeepsTheArtistFrozenAndSavesTheLoadedTitle
- m EditMode_BeforeTheSongHasLoaded_ArtistIsFrozen → the FrozenTitle test of the same state

#### SongFormViewModelFrozenTitleTests
- x EditMode_DeezerSong_TitleIsFrozen, EditMode_DeezerSong_SaveSendsTheLoadedTitle ⇒ EditMode_DeezerSong_TitleTextChangeKeepsTheArtistFrozenAndSavesTheLoadedTitle (D1)
- x EditMode_LocalOnlySong_TitleIsEditable ⇒ EditMode_SaveEditedTitle_SendsNewTitleAndKeepsIdentity (D1)
- x AddMode_AfterDeezerPick_TitleIsEditable, AddMode_PickWithUnchangedTitle_SaveKeepsTheIdentity ⇒ TitleReleased_TextUnchanged_SaveKeepsTheDeezerIdentityAndImage (D1)
- m TitleChangedThenTypedBack_ArtistIsEditable* → the same case's SaveSendsNoExternalIdentity test

#### SongFormViewModelImageTests
- x TitleOption_RemoteRow_ShowsPlaceholderAndAppleMusicLabel, TitleOption_LocalRow_SupportingTextIsArtistOnly ⇒ merged TitleOption_SupportingAndTrailingText (D1)
- x Save_AfterDeezerPick_RequestCarriesCoverNotFallbackAndArtistImage, Save_AfterFailedOutcome_NextSaveStillCarriesBothImages ⇒ Save_AfterNeedsDecisionOutcome_NextRequestStillCarriesBothImages (D1)
- x SelectTitle_RemoteOption_LeavesLyricsAndKaraokeUrlsAndWritesNothing ⇒ NonBlankLyricsAtPickTime_StartsNoLookup (D1)
- x Save_AfterDeezerPickThenXOnArtist_DropsBothImages, Save_LocalArtistPickWithNoDeezerPick_SendsNoImages ⇒ Save_DeezerPickThenXOnArtistThenLocalArtistPick_SendsNoImages (D1)
- x Save_EditModeAfterDeezerPick_SendsNullImages (D6, state cannot occur)
- m the seven TitleOption supporting/trailing text tests → TitleOption_SupportingAndTrailingText
- m LocalRowWithSongImage + RowWithNoImages → TitleOption_ImageOrPlaceholder
- m ArtistOption with and without image → ArtistOption_ImageOrPlaceholder

#### SongFormViewModelLoadingTests
- x AddMode_IsSongLoadingIsFalse (D3)
- x EditMode_WhileTheSongLoads_IsSongLoadingIsTrue ⇒ Save_WhileTheSongLoads_DoesNothing (D1)
- m LoadThrows + SongNotFound → EditMode_LoadFails

#### SongFormViewModelLyricsOnOpenTests
- x EditLoad_DeezerSongBlankLyricsNoOrigin_StartsOneLookup, LookupOnOpen_Match_FillsTheBlankLyricsField ⇒ Save_BlankFieldAndStoredMatch_SendsTheMatch (D1)
- x LookupOnOpen_MatchAfterTheUserTyped_KeepsTheTypedText ⇒ Save_TypedLyrics_SendsTheTypedTextWhateverTheLookupReturned (D1)
- x LookupOnOpen_NoAnswer_ShowsNoMessage, Save_BlankFieldAndNoAnswer_SendsBlankLyrics (D3)
- x CancelLyricsLookupOnOpen_CancelsTheToken ⇒ Save_WhileLookupOnOpenRuns_CancelsItAndWaitsBeforeTheWrite (D1)
- x Save_AfterPickLookupFound_RequestCarriesFound, Save_AfterPickLookupNoMatch_RequestCarriesNoMatch ⇒ AddMode_TitleChangedAfterPick_SaveKeepsThePickLyricsOutcome (D1)
- x Save_WhilePickLookupRuns_RequestCarriesNoPickLookup ⇒ Save_AfterClearTitleOrNewerPick_RequestCarriesNoPickLookup (D1)

#### SongFormViewModelLyricsTests
- x NoMatch_LeavesLyricsBlank, TypedThenEmptiedWhileLookupPending_AnswerFillsTheField (D3)
- x SecondPick_AfterFillAndEdit_StartsNoLookupAndKeepsTheText ⇒ NonBlankLyricsAtPickTime_StartsNoLookup (D1)
- x Lookup_CallsNoSaveMethodOfSongService_DuringOrAfter (D2)
- x LocalPick_NavigatesAndStartsNoLookup ⇒ SelectTitle_LocalOptionWithOtherInput_StillNavigates (D1)
- m pick with and without local artist (2→1); placeholder reads and raises (2→1)
- m lookup cancelled by ClearTitle, ClearArtist, Save → UserAction_CancelsTheLookup
- m ClearTitle/ClearArtist after fill, after fill and edit → ClearField_AfterFill_LyricsRule (check the fill happened first)

#### SongFormViewModelPendingLinkTests
- x HasUnsavedChanges_FreshlyHydratedEditForm_IsFalse ⇒ LoadedForm_NothingTouched_IsClean (D1)
- x HasUnsavedChanges_AfterTitleEdit_IsTrue ⇒ LoadedForm_ValueChanged_IsUnsaved (D1)
- x ConfirmLeaveAsync_ResolvesWithTheUsersChoice ⇒ Cancel_ChangedForm_FollowsTheAnswer (D1)
- m DoesNotWriteToDatabase + AddsVideo_ShowsAddedMessage → SharedLink_EditMode_ShowsPendingRowAndMarksFormUnsaved
- m same link twice + already listed (2→1)

#### SongFormViewModelPictureTests
- x PickImage_Upload_ChangesTheFormPictureOnlyAndCallsNoSave, FormPicture_AddModeUploadThenDeezerPick_IsTheUpload, Save_AddModeUpload_RequestCarriesTheUploadedReference ⇒ Upload_ThenDeezerPickAndSave_SendsTheUpload (D1)
- x RemoveImage_EditMode_ChangesTheFormPictureOnlyAndCallsNoSave, RemoveImage_EditMode_LeavesNoPicture ⇒ Save_EditModeRemove_SendsNullWithImageChangedTrue (D1; move the "picture leaves the screen" check)
- x FormPicture_AddModeDeezerPick_IsThePendingCover ⇒ RemoveImage_ThenDeezerPick_SetsAPictureAgain (D1)
- x FormPicture_EditMode_IsTheStoredPicture ⇒ Save_EditModeUntouched_SendsStoredReferenceWithImageChangedFalse (D1)
- x FormPicture_EditModeUpload_IsTheUpload, Save_EditModeUpload_SendsUploadWithImageChangedTrue ⇒ Save_AfterFailedOutcome_KeepsTheUploadForTheNextSave (D1)
- x FormPicture_DeezerPickWithArtistImageOnly_HasNoPicture ⇒ FormDisplaySource_PickWithArtistImage_ShowsArtistWithoutAFormPicture (D1)
- x PickImage_Replace_SecondUploadReplacesTheFirst (D3)
- x EditMode_LoadedArtistNotReleased_SendsTheStoredArtistId ⇒ merged SaveAsync_EditMode_AfterHydration_SendsAllStoredFields (D1)
- x EditMode_SaveFailedOnArtist_ShowsTheMessageOnTheArtistField ⇒ SaveCommand_BlankArtist_PassesToServiceAndShowsItsArtistError (D1)
- x Preview_LateAnswerAfterClear_Ignored ⇒ Preview_LateAnswerForPreviousArtist_Ignored (D1)
- m ImageHintText_IsOneShortLine + ArtistPictureShown_IsEmpty (2→1)
- m Preview for picked, typed, shared, remote pick, preset artist → Preview_ShowsForEveryWayAnArtistIsSet
- m Preview_UploadWins → Credit_SongPictureOrPlaceholder_Hidden

#### Other song form files
- x ResetForm_ThenSharedLinkWithNoVideoInfo_AttachesLinkWithBlankTitle ⇒ SharedLink_AddMode_PrefillUnavailable_LeavesFormUntouched (ResetRegression, D1)
- x SharedLink_AddMode_MatchStartsLyricsLookup ⇒ Match_FillsEmptyLyrics (SharedPrefill, D1)
- x NewForm_PicturePicked_IsUnsaved ⇒ LoadedForm_ValueChanged_IsUnsaved (UnsavedChanges, D1)
- x NewForm_PendingVideoLink_IsUnsaved ⇒ PickedVideo_AddsAPendingRowAndLeavesTheRestOfTheForm (UnsavedChanges, D1)
- x SharedLinkQuestion_KeepsItsWording (UnsavedChanges, D3)
- x EditMode_RowsAllTitled_NoLazyFillRuns (VideoInfo, D2)
- x PastedLink_DetailsUnavailable_PendingRowShowsDefaults ⇒ EditMode_LazyFillThrows_RowShowsDefaults_AndFailureIsLogged (VideoInfo, D1)
- x Dto_WithDetails_DisplaysThem (VideoInfo, D3)
- x LaunchYouTubeSearch_ArtistChangedAfterNavigation_SearchesTheCurrentArtist ⇒ LaunchYouTubeSearch_PassesTheEscapedSearchText (YouTubeSearch, D1)
- x PickedVideo_Twice_IsListedOnce ⇒ AddFromPasteAsync_NewSongMode_DuplicateUrl_ShowsError (YouTubeSearch, D1)
- m SharedPrefill: PrefillUnavailable + PrefillThrows (2→1); UnsavedChanges: picture picked and removed become rows of LoadedForm_ValueChanged_IsUnsaved

#### Song lists, picker, player
- x OpenedFromWaitingRowSongArea_TargetsThatEntry ⇒ Pick_CallsSetSongAsync (SongPickerSheet, D1)
- x ArtistIdChangedAfterFirstLoad_ReloadsCatalogForNewArtist ⇒ ArtistIdChangedWhileSearchIsRunning_StillReloadsCatalogForNewArtist (SongsViewModelBug086, D1)
- x ArtistIdSetBeforeFirstLoad_DoesNotPreLoad_InitializeLoadsCatalog, ApplyQueryAttributes_ArtistWithZeroCatalogRows_KeepsNameAsTitle ⇒ ApplyQueryAttributes_BeforeFirstLoad_InitialLoadTargetsThatArtistWithTitle (SongsViewModelBug086, D1)
- m CatalogDelete confirm text for one and three songs (2→1); YouTubePlayer BuildsHtml + Stop_ClearsSource (2→1); YouTubeSearchViewModel NewVideo_OffersAddWithoutSending → Add_SendsOneMessagePerVideo

#### CrudListViewModelBaseTests
- x InitializeAsync_SecondCall_TogglesIsInitialLoading ⇒ LaterVisit_ShowsShimmerUntilTheNewRowsApply (D1)
- x LongPressItem_InSelectionMode_OpensItemActionsAndKeepsSelection ⇒ HandleBack_ConsumesLayersInOrderThenReturnsFalse (D1)
- x TapItem_NonTItemParameter_IsNoOp, LongPressItem_NonTItemParameter_IsNoOp, ToggleItemSelection_NonTItemParameter_IsNoOp, OpenItemMenu_NonTItemParameter_IsNoOp (D3)
- x OpenItemMenu_InBrowseMode_SetsTargetAndOpensMenu ⇒ DeleteItem_FromMenu_ClosesMenuAndOpensConfirmForTarget (D1)
- x EditItem_FromMenu_ClosesMenuAndNavigatesToTarget ⇒ the EditItemAction test (D1)
- x DismissItemMenu_ClosesMenuWithoutSideEffects ⇒ SetIsItemMenuOpenFalse_ClearsTarget (D1)
- x SetIsItemMenuOpenFalse_WhenAlreadyClosed_IsNoOp, ItemMenuActions_ByDefault_IsEmpty, ItemMenuItems_Default_IsEditThenDelete, ItemMenuItems_IsBuiltOnce, ExecuteItemMenuAction_WithNullTarget_DoesNotRunAction, OpenItemMenu_Twice_KeepsSameTargetAndMenuOpen (D3)
- x ItemMenuActions_DerivedVm_KeepsDeclaredOrder ⇒ ItemMenuItems_WithPageActions_EditActionsDelete (D1)
- m SearchText_RapidChanges_OnlyFetchesFinalQuery → CrudListStaleLoad TypingFasterThanTheDebounce test (add the fetch count)
- m ToggleItemSelection in browse and selection mode (2→1); ItemMenuItems_PageAction_Command* → ItemMenuItems_WithPageActions_EditActionsDelete

#### Loading hold
- x Search_ShowsShimmerUntilTheNewRowsApply ⇒ SupersededSearch_DoesNotEndTheShimmerEarly (LoadingHoldShimmer, D1)
- x Search_InDebugBuild_HoldsTheShimmer, PullToRefresh_InDebugBuild_DoesNotWait (LoadingHoldShimmer, D6)
- WHOLE FILE LoadingHoldTests (D6). It defines `LoadingHoldCollection`, used by LoadingHoldShimmerTests: move that definition first.

#### Unit of work
- WHOLE FILE ArtistServiceReadScopeTests, PersonServiceReadScopeTests, SongServiceReadScopeTests, SongKaraokeUrlServiceReadScopeTests, VenueCatalogServiceReadScopeTests (one rule copied per service; proven by UnitOfWorkLifetimeTests and the architecture gate; the page-number guards have no survivor `!`)
- WHOLE FILE PagedListConcurrencyTests ⇒ ExecuteAsync_TwoOverlappingUnitsOfWork_SeeDistinctContexts (D1)
- WHOLE FILE UnitOfWorkCompositionTests (D3/D6; MauiProgram_RegistrationShape_MatchesTestHost `!`, a break there shows at app start)
- x Artist_CreateThenReadThenUpdate_* ⇒ the Bug078 test (Bug068Regression, D1)
- x Venue_CreateThenReadThenUpdate_* (Bug068Regression, D5, never reproduced the bug)
- x ExecuteAsync_SuccessTuple_CommitsMutation ⇒ FlushAsync_InsideSuccessfulUnitOfWork_MaterialisesGeneratedKeyAndPersists (SaveSkip, D1)
- x ExecuteAsync_FailureTupleAfterUpdate_LeavesOriginalValue ⇒ the FailureTuple test (SaveSkip, D1)
- x ExecuteAsync_NoSignalOverload_AlwaysSaves ⇒ ExecuteReadAsync_NestedWrite_OpensOwnScope_AndPersists (SaveSkip, D1)
- x ExecuteAsync_FailureTupleAfterExecuteUpdate_RollsBackTheUpdate ⇒ the ExecuteDelete rollback test (SaveSkip, D1)
- x FlushAsync_ThenThrow_RollsFlushedRowBack ⇒ CreateSongWithUrlsAsync_ThrowAfterArtistStaged_RollsBackBoth (SaveSkip, D1)
- x CreateSongWithUrlsAsync_NewArtist_UsesOneAppDbContextAcrossTwoLevels ⇒ CreateSongWithUrlsAsync_ThrowAfterArtistStaged_RollsBackBoth (D2)
- x ExecuteAsync_ThreeSequentialCalls_CaptureThreeDistinctDisposedContexts ⇒ ExecuteAsync_TwoOverlappingUnitsOfWork_SeeDistinctContexts (D1)
- m SaveSkip: OutcomeWithSuccessFalse → the FailureTuple test; Unmarked, Primitive, NonBoolTuple, EmptyTuple → ExecuteAsync_ResultWithoutSignal_FailsClosed

## B. Other view models, components, domain, architecture

#### Whole files
- WHOLE FILE AboutViewModelTests, MenuItemShapeTests, AutocompleteSuggestionTests, PassthroughUnitOfWorkTests, QueueEntryViewTests, SearchConstantsTests, SongKaraokeUrlEntityTests (D3), WikidataRegistrationTests (D5)
- WHOLE FILE ImageReferenceRulesVenueTests, after moving its rows to ImageReferenceRulesTests

#### Queue and shell
- x AlreadyInQueue_ClosesSheet_RaisesAlreadyInQueue ⇒ AddSingerAlreadyInQueue_ShowsMessageInLiveFeedback (AddSingerSheet, D1)
- x Exit_KeepEditing_StaysOnForm ⇒ Exit_TwoChangedForms_AsksEachAndStopsAtKeepEditing (AppShellExit, D1)
- x EndEvent_Cancelled_NoCall (EndEvent, D3)
- x ShowFeedback_SchedulesClearAfterFourSeconds_AndClears, FeedbackLine_ShowsTransientMessage ⇒ ShowFeedback_NewerMessage_OldTimerDoesNotWipeIt (D1)
- x CanDrag_Started_ReturnsTrue ⇒ NonWaitingRows_NotDraggable (Finished, D1)
- x RowActions_Started_StillCallService ⇒ Swipe_ExposesAbsentAndMoveToEnd (Finished, D1; also TickReady_CallsSetReadyAsync_NotUndoable)
- x Finish_NeedsReadyDecision_SetsCandidateAndAfterFinishTrue_CallsHook ⇒ MoveToEndChosen_ReopensIfNeedsReadyAgain_KeepsAfterFinishFlag (NowSinging, D1)
- x Absent_CallsMarkAbsentAsync ⇒ MoveToEndChosen_OpenedFromAbsent_CallsMoveToEndOfNext3AsyncWithExtendsPreviousFalse (NowSinging, D1)
- x ChangeSong_SetsPickerTargetToSingingEntry ⇒ ChangeSong_OpensPickerForNowSinging (NowSinging, D1)
- x NobodySinging_ShowsNobodyOnStage ⇒ PrimaryButton_StateDriven (NowSinging, D1)
- x Open_WhenNobodySings_DoesNotNavigate, Dismiss_Cancel_Back_TapOutside_CallsNoService, DoneAndAbsentSections_CollapsedWithCountTitles, Return_DoesNotAlterState (D3)
- x QueueNeverUpdatesPlayCount (Performance, D2)
- x Started_ExcludesPausedSeconds ⇒ Paused_FrozenAtPausedAt_NoOneSecondTick (both timer files, D1; Performance survivor is Paused_TimerFrozenAtPausedAt_NoTick)
- x Paused_DisablesPrimary_ShowsResumeAndAddSinger_ReadyCommandExists ⇒ PrimaryButton_StateDriven (Undo, D1)
- x IsEditVisible_OnlyForCreated, IsDeleteVisible_OnlyCreatedWithZeroEntries ⇒ RowMenuCommands_CanExecute_FollowRowRules (Queue, D1)
- x Load_UsesCrudListBaseOffUiThread_ShimmerFlag ⇒ InitializeAsync_WithSynchronizationContext_ExecutesFetchOffContext (Queue, D4)
- m EndEvent_Confirmed_CallsFinishAsync_ThenReadOnly + EndEvent_Confirmed_ClearsUndoTarget → EndEvent_Confirmed
- m EndEvent_Refused_DoesNotClearUndoTarget + EndEvent_Refused_ShowsRefusalMessage_AndClosesSheet → EndEvent_Refused
- m CanDrag_Finished_ReturnsFalse + ToggleReady_Finished_DoesNotCallService + SwipeActions_Finished_DoNotCallService + Drop_Finished_DoesNotCallService + RemoveRow_WhenFinished_IsNoOp → Finished_RowActionsDoNothing
- m NeedsReadyDecision_OpensReadyCheckSheetWithCandidate + both MoveToEndChosen_*_CallsMoveToEndOfNext3Async* → MoveToEnd_FromFinishOrAbsent_SetsExtendsPrevious (keep the Finish and Absent rows)
- m Started_OneSecondTick_UpdatesTimer + Started_OneSecondTick_AdvancesElapsedText → Started_TickAdvances
- m Paused_FrozenAtPausedAt_NoOneSecondTick + Paused_ElapsedText_NotTicking → Paused_Frozen (keep the paused-seconds value)
- m Finished_AllMutatingControlsDisabled_IncludingUndo_UndoHidden + AddSingerButton_VisibleExceptWhenFinished → Controls_FollowEventStatus
- m Mechanical_NoSong_ShowsNoVideo + Mechanical_SongWithoutVideo_ShowsNoVideo + Bandoke_NoSong_ShowsNoSongSelected → MissingSongOrVideo_ShowsMessage
- m both SettingsViewModelTests → InitializeAsync_RemovesKey_AndSurvivesStorageFailure

#### ArtistFormViewModelTests
- x ValidateNameCommand_PristineField_DoesNotSetError ⇒ OnArtistNameChanged_DuringHydration_DoesNotDirtyOrValidateOnBlur (D1)
- x ValidateNameCommand_DirtyInvalidField_SetsError, ValidateNameCommand_DirtyValidField_NoError, OnArtistNameChanged_WhileInError_StillInvalid_KeepsError ⇒ OnArtistNameChanged_WhileInError_ClearsErrorWhenValid (D1)
- x SaveCommand_ValidName_CallsCreate ⇒ Save_NameChanged_StoresNoId (D1)
- x SelectName_LocalPick_NavigatesToArtistEditFormReplacingAddForm, SelectName_LocalPick_DoesNotFillNameOrCreate ⇒ SelectName_LocalPickWithSpecialCharacters_EscapesArtistNameInRoute (D1)
- x SelectName_DeezerPickThenSave_CreatesWithPickedExternalIdentity ⇒ Save_PickedNameUnchanged_StoresWikidataId (D1)
- x SaveCommand_EditModeRename_CallsUpdate ⇒ Save_EditModeUntouchedPicture_StoresNoPicture (D1)
- x Open_Description_UsesProfileForArtist ⇒ HasUnsavedChanges_LoadedArtist_IsFalse (D1)
- x OnArtistNameChanged_TrailingWhitespace_CounterUsesTrimmedLength, NameOptionSource_ForwardsCancellationTokenToRemote (D2)
- x IsNameSearchEnabled_EditMode_IsFalse, IsNameSearchEnabled_AddMode_IsTrue (D3)
- m SelectName_DeezerPick_FillsNameAndLocksWithoutNavigating + ClearName_AfterDeezerPick_EmptiesNameAndUnlocks + ClearName_ClearsNameSupportingText → RemotePick_LocksName_ClearEmptiesAll
- m NameOptionSource_StatusOffline_SetsArtistOfflineNote + NameOptionSource_StatusUnavailable_SetsUnavailableNote + NameOptionSource_OfflineThenOk_ClearsNote → NameOptionSource_Status_SetsNote
- m NameOptionSource_LocalThenRemote_LocalRowsFirstWithSupportingText + SupportingText_Wikidata → NameOptionSource_LocalFirst_WithSupportingText
- m Save_PickedNameUnchanged_StoresWikidataId + Save_Add_Enqueues → Save_PickedName_StoresIdAndStartsPhotoLookup

#### ArtistFormViewModelImageTests
- x ImageHintText_IsOneShortLine ⇒ Preview_Shown_HidesHelperLine (D1)
- x FormPicture_AfterUpload_IsTheUpload ⇒ PickImage_ImportFails_ShowsMessageAndKeepsFormPicture (D1)
- x FormPicture_DeezerPickAfterUpload_KeepsTheUpload, FormPicture_ClearNameAfterUpload_KeepsTheUpload ⇒ Preview_UploadWins (D1)
- x FormPicture_Remove_LeavesNoPicture ⇒ HasUnsavedChanges_UploadThenRemove_IsFalse (D1)
- x FormPicture_EditMode_IsTheStoredPicture ⇒ Credit_EditModeStoredPhoto_ShownUntilRemoved (D1)
- x FormPicture_EditModeUpload_IsTheUpload ⇒ Save_EditModeUpload_StoresTheUpload (D1)
- x FormPicture_EditModeRemove_IsNone ⇒ Save_EditModeRemove_StoresNull (D1)
- x Save_AddModeWithoutPicture_StoresNoPicture, Save_ReleasedDeezerNameChanged_StoresNoPicture ⇒ Preview_Pick_ShowsPhotoNotSaved (D1/D5)
- x Save_AfterPickThenClear_CreatesWithoutProvider ⇒ Save_NameChanged_StoresNoId (D1)
- x Save_ReleasedDeezerNameChangedWithUpload_StoresTheUpload ⇒ Save_AddModeWithUpload_StoresTheUploadOnTheNewArtist (D1)
- x FormPicture_NewArtist_IsNone, ReleaseByTap_AfterDeezerPick_KeepsTheText (D3); Preview_EditModeBlur_NoRequest (D2)
- m the three NameOptionSource row tests → NameOptionSource_Row_Avatar
- m Save_CreateFails_StoresNoPicture + Save_UpdateFails_StoresNoPicture → Save_Fails_StoresNoPicture
- m Save_AddModeStoringPictureFails_ShowsMessageAndSwitchesToEditMode + Save_AfterStoringPictureFailed_NextSaveUpdatesAndStoresThePicture → Save_StoringPictureFails_NextSaveRetries
- m Preview_Shown_HidesHelperLine + Preview_NameChanged_DropsThePhoto → Preview_ShownThenNameChanged

#### ArtistFormViewModelUnsavedChangesTests, ArtistsViewModelDeleteConfirmTests
- x HasUnsavedChanges_NewForm_IsFalse ⇒ HasUnsavedChanges_UploadThenRemove_IsFalse (D1)
- x HasUnsavedChanges_TypedName_IsTrue, HasUnsavedChanges_PickedSuggestion_IsTrue ⇒ Cancel_KeepEditing_StaysWithValues (D1)
- x HasUnsavedChanges_NewFormUpload_IsTrue ⇒ HasUnsavedChanges_CreatedWithoutPicture_StaysTrueUntilPictureRemoved (D1)
- x SelectName_LocalPickOnChangedForm_NeverAsks ⇒ SelectName_LocalPickWithSpecialCharacters_EscapesArtistNameInRoute (D1)
- x Save_ChangedForm_NeverAsks (D3)
- m Cancel_ChangedForm_ShowsSheetAndStays → Cancel_KeepEditing_StaysWithValues; both delete-confirm tests → ConfirmText_MentionsCatalogEntries

#### EventFormViewModelTests
- x SelectVenue_SetsIdAndName_ClearsError ⇒ Save_AfterPickingVenue_SendsPickedVenueId (D1)
- x ClearVenue_ResetsIdAndName, PageTitle_FollowsEventId, ScheduleError_ClearsWhenEndChanges (D3)
- m Save_Valid_CallsCreateAsync_AndCloses + Save_AfterPickingVenue_SendsPickedVenueId → Save_New_SendsPickedVenueAndCloses
- m Save_EditMode_CallsUpdateAsync_PrefilledFromEvent + Load_EditMode_PrefillsVenueName → EditMode_PrefillsAndUpdates
- m Save_ServiceReturnsFieldMessage_ShownUnderField + OpenForNonCreatedEvent_IsRefusedByService_MessageShown → Save_Refused_MessageShownInPlace

#### PersonFormViewModel (all files), PersonsViewModelTests
- x SuggestionSelected_NonPersonData_DoesNotNavigate (Bug044, D3)
- x SaveCommand_NameOnlyNoNamesake_SavesWithoutSheet ⇒ SaveCommand_CreateMode_NoSameNameMatch_SavesWithoutSheet (Bug088, D1)
- x SaveCommand_EditModeNameOnlyWithNamesake_SheetHidesSaveAnyway ⇒ SaveCommand_NameOnlyWithNamesake_SheetHidesSaveAsNew (Bug088, D1)
- x SameNameSaveButtonText_CreateMode_IsSaveAsNew, SameNameSaveButtonText_EditMode_IsSaveAnyway, DismissSameNameSheetCommand_ClosesSheetWithoutSaving (Bug088, D3)
- x OpenSameNameCommand_ClearsNameSuggestions (Bug088, D5)
- x SaveCommand_EmptyName_SetsNameHasError, SaveCommand_InvalidEmail_SetsEmailHasError ⇒ SaveCommand_MultipleInvalidFields_SetsHasErrorOnAllOfThem (D1; move the error-text check)
- x SaveCommand_InvalidBirthday_SetsBirthdayHasError ⇒ SaveCommand_DayWithoutMonth_ShowsErrorOnMonthAndDoesNotSave (D1)
- x SaveCommand_CreateMode_ValidInputs_CallsCreateAsync ⇒ SaveCommand_CreateMode_PassesDayAndMonthToService (D1)
- x SaveCommand_EditMode_ValidInputs_CallsUpdateAsync ⇒ SaveCommand_EditMode_NameUnchanged_DoesNotQuerySameName (D1)
- x SearchPersonsCommand_ShortTerm_SetsEmptySuggestions ⇒ NameOptionSource_SearchAsync_BelowTrimmedThreshold_ReturnsEmptyAndSkipsService (D1)
- x SearchPersonsCommand_ValidTerm_MapsToDtos ⇒ NameOptionSource_SearchAsync_ReturnsMappedServiceResults_AndPassesToken (D1)
- x ValidateNameCommand_PristineField_DoesNotSetError ⇒ OnPersonNameChanged_DuringHydration_DoesNotDirtyOrValidateOnBlur (D1)
- x ValidateNameCommand_DirtyInvalidField_SetsError, ValidateNameCommand_DirtyValidField_NoError, OnPersonNameChanged_WhileInError_StillInvalid_KeepsError ⇒ OnPersonNameChanged_WhileInError_ClearsErrorWhenValid (D1)
- x ValidateEmailCommand_PristineField_DoesNotSetError ⇒ OnPersonEmailChanged_DuringHydration_DoesNotDirtyOrValidateOnBlur (D1)
- x ValidateEmailCommand_DirtyInvalidField_SetsError ⇒ OnPersonEmailChanged_WhileInError_ClearsErrorWhenValid (D1)
- x Months_HoldsEnglishNamesJanuaryToDecember ⇒ QueryParams_Hydration_PreSelectsDayAndMonth (D1)
- x IsEditMode_WhenPersonIdNull_ReturnsFalse, IsEditMode_WhenPersonIdSet_ReturnsTrue, PageTitle_WhenNotEditMode_ReturnsNewSinger, PageTitle_WhenEditMode_ReturnsEditSinger, ShowCharacterCounter_ShortName_IsFalse, QueryParams_EmptyValues_LeaveDropdownsEmpty (D3)
- x OnPersonNameChanged_TrailingWhitespace_CounterUsesTrimmedLength, BirthdayDropdown_NotInError_DoesNotValidate, QueryParams_Hydration_DoesNotValidate (D2)
- x NewForm_ValueEntered_IsUnsaved ⇒ LoadedForm_ValueChanged_IsUnsaved (UnsavedChanges, D1)
- x ConfirmLeave_ThroughInterface_ReturnsTheAnswer ⇒ Cancel_ChangedForm_FollowsTheAnswer (UnsavedChanges, D1)
- x SuggestionPick_ChangedForm_NavigatesWithoutAsking ⇒ SuggestionSelected_NavigatesWithReplacingRelativeRoute_NotAStackedPush (UnsavedChanges, D1)
- PersonsViewModelTests, KEEP ONLY InitializeAsync_EmptyDb_SetsIsEmptyNoPersons (D3)
- m the other two Bug044 tests → SuggestionSelected_ReplacesFormAndCarriesBirthday
- m SaveCommand_CreateMode_SameNameMatchExists_OpensSheetWithoutSaving + SaveCommand_SameNameSheetOpens_ClosesNameDropDown → Create_SameName_OpensSheet
- m SaveCommand_CreateMode_NoSameNameMatch_SavesWithoutSheet + SaveCommand_CreateMode_QueriesSameNameWithFormValues → Create_NoMatch_QueriesAndSaves
- m SaveCommand_EditMode_NameChanged_QueriesSameNameExcludingSelf + SaveCommand_EditMode_NameChangedMatchExists_OpensSheetWithoutUpdating → Edit_NameChanged_SameName_OpensSheet
- m the one-to-four same-name singer tests → SameNameSheet_TitleAndMoreLine
- m SaveCommand_NameOnlyWithNamesake_SheetHidesSaveAsNew + SaveCommand_WithEmailAndNamesake_SheetKeepsSaveAsNew + SaveCommand_WithBirthdayOnlyAndNamesake_SheetKeepsSaveAsNew → SaveAsNew_OfferedOnlyWithContact
- m OpenSameNameCommand_ListedSinger_ClosesSheetAndNavigatesToEdit + OpenSameNameCommand_ClosesNameDropDown → OpenSameName_NavigatesAndCloses
- m SelectedBirthMonth_Change_RebuildsDaysForThatMonth + Days_NoMonthSelected_Holds1To31 → Days_FollowMonth; the two SelectedBirthMonth_Day*ForNewMonth_* → MonthChange_KeepsOnlyValidDay
- m SaveCommand_DayWithoutMonth_ShowsErrorOnMonthAndDoesNotSave + SaveCommand_MonthWithoutDay_ShowsErrorOnDayAndDoesNotSave → Save_HalfBirthday_ShowsErrorOnMissingPart
- m Cancel_ChangedForm_AsksAndStaysUntilAnswered + Cancel_ChangedForm_FollowsTheAnswer → Cancel_ChangedForm_AsksAndFollowsTheAnswer

#### VenueFormViewModel (all files), VenueMapPickerViewModelTests
- x PickImage_Success_SetsFormPicture ⇒ SaveCommand_AddModeWithPicture_SendsPictureReference (Profile, D1)
- x SaveCommand_DuplicateAddress_ShowsStreetAddressError ⇒ SaveCommand_CountryOnly_ShowsStreetAddressError (Profile, D1)
- x PlacePicked_NoAddressFields_KeepsFormAddress ⇒ Merge_PlaceHasNoAddress_KeepsCurrentAddress (Profile, D4)
- x PlacePicked_NonBlankName_IsKept ⇒ Merge_TypedCurrentName_IsKept (Profile, D4)
- x PlacePicked_EmptyPictureSource_SendsNoRequest ⇒ PlacePicked_ResolverReturnsNull_KeepsNoPictureAndShowsNoError (Profile, D1)
- x NewForm_InAddMode_HasNoFormPicture, SaveCommand_Failure_KeepsFormPicture, MapButtonText_WithoutCoordinates_IsPickOnMap, MapButtonText_WithCoordinates_IsChangeOnMap, NoPlacePicked_FormUnchanged, HandEditOfAddressField_KeepsCoordinates (Profile, D3)
- x PickImage_DoesNotCallService, OnVenueNameChanged_TrailingWhitespace_CounterUsesTrimmedLength (D2)
- x ValidateNameCommand_DirtyInvalidField_SetsError, ValidateNameCommand_DirtyValidField_NoError, OnVenueNameChanged_WhileInError_StillInvalid_KeepsError ⇒ OnVenueNameChanged_WhileInError_ClearsErrorWhenValid (D1)
- x LoadedForm_NothingTouched_IsClean ⇒ Cancel_CleanForm_LeavesWithoutAsking (Venue UnsavedChanges only, D1)
- x LoadedForm_PicturePicked_IsUnsaved ⇒ NewForm_NameOrPicture_IsUnsaved (Venue UnsavedChanges, D1)
- x LoadedForm_PlacePickedOnMap_IsUnsaved ⇒ LoadedForm_ValueChanged_IsUnsaved (Venue UnsavedChanges, D1)
- x PickOnMap_ChangedForm_DoesNotAsk (Venue UnsavedChanges, D3)
- x InitializeAsync_FormCoordinates_CentresOnThemWithMarkerAndNoSearch ⇒ InitializeAsync_CoordinatesParsedWithInvariantCulture_UnderPortugueseBrazil (MapPicker, D1)
- x InitializeAsync_NothingKnown_ShowsWorld ⇒ FirstView_NothingKnown_ShowsWholeWorldAtZoom2WithoutMarker (MapPicker, D4)
- x CancelPendingSearch_WhenThePageIsLeft_CancelsTheSearchToken ⇒ MapTap_CancelsAPendingSubmitSearch (MapPicker, D1)
- x OnMapTappedAsync_WithoutConfirm_SendsNoMessage (MapPicker, D3)
- m PlacePicked with resolver null, no download, import refused → PlacePicked_NoUsablePicture_ShowsNoError
- m InitializeAsync_SearchFindsNothing_FallsBackToLastPlace + InitializeAsync_SearchUnavailable_FallsBackToLastPlace → InitializeAsync_NoHit_FallsBackToLastPlace
- m SearchCommand_WithPlaces_ShowsResultsUntilOneIsSelected + SelectResultCommand_SelectsCentresWithoutReverseLookup → Search_SelectResult; the four OnMapTappedAsync outcome tests → MapTap_Outcomes

#### Components, contracts, converters, registration, extensions
- x AddRange_NullItems_NoOp, AddRange_EmptyItems_NoOp (ObservableRange, D3)
- AutocompleteFieldCharacterizationTests, KEEP ONLY Search_QualifyingQuery_WaitsTheDebounceDelayBeforeAskingTheSource (D1)
- x DropDownRowHeight_FollowsFontScale (LayoutRules, D3)
- x ShouldRequestOptions_NormalisedQueryBelowMinimum_ReturnsFalse ⇒ ShouldRequestOptions_BelowTrimmedThreshold_ReturnsFalse (FieldLogic, D1)
- x ShouldRequestOptions_PaddedTwoCharsNormalised_ReturnsTrue ⇒ ShouldRequestOptions_EditableSearchOnTrimmedTwoChars_ReturnsTrue (FieldLogic, D1)
- x LockAfterPick_PickLockDisabled_None_ReturnsFalse ⇒ LockAfterPick_None_ReturnsFalse (FieldLogic, D1)
- x ShouldForwardBlur_NotPickBlur_ReturnsTrue ⇒ ShouldForwardBlur_NoPickEditable_ReturnsTrue (FieldLogic, D1)
- x SearchQuery_TrimsAndCollapsesWhitespace ⇒ NormalizeSearchQuery_ExtraWhitespace_CollapsesAndTrims (FieldLogic, D1)
- x Cancel_InFlightSearch_ThrowsOperationCanceled ⇒ FilterAsync_CancelledWhileSearchIgnoresToken_ThrowsOperationCanceled (FilterSf, D1)
- x GetHighlightIndex_ReturnsNoHighlight, Select_NullCommand_DoesNotThrow, Select_DoesNotCloseWhenCloseOnItemSelectedFalse (D3)
- x the three SongListItemDtoTests SupportingText tests (D3)
- x Convert_UnknownInput_DoesNothing, Convert_UndefinedValue_DoesNothing, ConvertBack_UndefinedSfValue_DoesNothing, IsOpenBack_NonBool_DoesNothing (SheetState, D6)
- x PageTypes_ContainsEntryForAboutRoute ⇒ PageTypes_ContainsEntryForEveryMenuRoute_ExceptSpecialCasedRoutes (D1)
- m the other four AddRange tests → AddRange_RaisesOneAddEvent (BUG-048)
- m FieldLogic: the other 35 → nine theories, one per method
- m FilterSf: FilterAsync_SearchReturnsOptions_ReturnsThemInTheSameOrder + FilterAsync_PassesTheTypedTextToTheSearch → Filter_PassesText_KeepsOrder (BUG-056); two SearchFails → one
- m LayoutRules EditingSession (2→1); MenuResolution (4→1); TapToEdit ShowsText (6→1), ShouldReleasePick (2→1)
- m PersonListItemDto IdentityLine (7→1, culture test stays); SheetState Convert (3→1), ConvertBack (4→1), IsOpen (5→1)
- m AppServicesRegistration and QueueRegistration: resolve tests → AddAppServices_Resolves; client tests → AddAppServices_HttpClientsConfigured (BUG-082)
- m StringExtensions: three pairs → three theories. Keep Normalization_NeverAltersCaseOrDiacritics.

#### Domain and architecture
- x IsLocal_WellFormed_ReturnsTrue ⇒ CreateLocal_Song_UsesSongsFolderAndLowercaseHex (ImageReference, D1)
- x ImageReferenceRules_MusicBrainzSong_HasNoStoredImage ⇒ ToDisplaySource_NullOrInvalid_ReturnsNull (ImageReference, D5)
- x ToDisplaySource_UrlWithSizeSegmentLarge_IsUnchanged ⇒ ToDisplaySource_OtherUrl_IsUnchanged (ImageReference, D5)
- x Pixels_AreThumbnail256AndLarge512, MaxLength_Is500 (D3)
- x AutomaticMatch_NoEqualName_Null ⇒ AutomaticMatch_LabelIgnoringCase_ReturnsFirstInOrder (MusicAct, D1)
- x GetDisplayName_NoEmailNoBirthday_ReturnsFullNameOnly, Normalize_NullInput_ReturnsEmptyAddress (D3)
- x IsEmpty_AllFieldsNull_IsTrue ⇒ Validate_EmptyAddress_IsValid (VenueAddress, D1)
- x IsEmpty_AllFieldsWhiteSpace_IsTrue ⇒ Merge_PlaceHasNoAddress_KeepsCurrentAddress (VenueAddress, D1)
- x IsEmpty_OneFieldFilled_IsFalse, Validate_BlankLine1AndBlankCity_ReportsLine1First ⇒ Validate_OnlyCountry_ReportsStreetAddressRequired (VenueAddress, D1)
- x Validate_TwoFieldsTooLong_ReportsTheFirstInFieldOrder, Validate_BlankLine1AndCityTooLong_ReportsRequiredBeforeLength (VenueAddress, D6)
- x Merge_PlaceHasAddress_ReplacesAddressWithPlaceAddress ⇒ Merge_PlaceAddressHasBlankFields_BlanksThoseFieldsInForm (VenuePlace, D1)
- x BuildResultsUrl_NeverUsesDataApiHost ⇒ BuildResultsUrl_BuildsResultsUrlWithKaraokeSuffix (YouTubeSearchLink, D5)
- x NoSourceFile_UsesGeolocationApi (NoLocationPermission, D6)
- m ImageReference, with the venue rows: Normalize (3→1, add a malformed venue row), CreateLocal (3→1), local display source (4→1), other display source (2→1), TryGetLocalFiles (2→1)
- m ImageUrl Normalize (3→1) and length (2→1); LyricsOrigin OnCreate (6→1), OnUpdate changed (2→1), NeedsLookupOnOpen (2→1); IsMusicAct (4→1); GetDisplayIdentifier (4→1); IsRemoteSong (2→1)
- m VenueAddress: Normalize (2→1), required fields (5→1), at maximum (2→1), Summary (3→1), ToSearchText (3→1), NormalizeCoordinates (4→1)
- m VenuePlace: FirstView (4→1), address and coordinates (2→1), name (3→1); YouTubeLink accepted (6→1, add IDs with `-` and `_`), rejected (2→1); YouTubeSearchLink (3→1)
- m Architecture: two manifest tests → Manifests_RequestNoLocation; ServicesDirectory_IsFoundAndNonEmpty + GovernedFieldDeclarations_MeetCountFloor → Gate_HasSomethingToScan. NoNativeDialogsTests stays.

## C. Song and artist services

#### SongServiceTests
- x CreateSongAsync_ValidInput_ReturnsSuccessAndEntity, CreateSongAsync_TitleTooLong_ReturnsFalse, CreateSongAsync_ArtistNotFound_ReturnsFalse, CreateSongAsync_DuplicateTitleForArtist_ReturnsFalse, CreateSongAsync_DuplicateIdentity_ReturnsSingleDuplicateMessage, CreateSongAsync_WithLyrics_PersistsLyrics ⇒ CreateSongAsync_CaseAndAccentVariantOfExistingTitle_IsRefused (D6, no app caller)
- x ValidateTitleInput_TitleTooLong_ReturnsFalse, ValidateTitleInput_ValidTitle_ReturnsTrue ⇒ merged ValidateTitleInput_Boundaries (D1)
- x UpdateSongAsync_ValidTitle_ReturnsSuccess ⇒ SaveFromFormAsync_EditImageNotChanged_KeepsTheStoredReference (D4)
- x UpdateSongAsync_DuplicateTitleExcludingSelf_ReturnsFalse, UpdateSongAsync_RenameIntoIdentityOfAnotherSong_FailsWithDuplicateMessage ⇒ UpdateSongAsync_RenameIntoCaseAndAccentVariantOfAnotherSong_IsRefusedAndNothingChanges (D4)
- x UpdateSongAsync_TitleEditedOnDeezerSong_RefusedAndIdentityKept ⇒ merged SaveFromForm_RemoteSongTitleChange_Refused (D1)
- x UpdateSongAsync_ExternalIdentityHeldByAnotherSong_Fails, UpdateSongAsync_WithExternalIdentity_PersistsProviderAndId, UpdateSongAsync_BothArtistIdAndNewArtistName_Rejected, UpdateSongAsync_NullArtistId_KeepsExistingArtist, ExistsByTitleForArtistAsync_TitleWithExtraWhitespace_ComparesNormalizedTerm, CreateSongWithUrlsAsync_BothArtistIdAndNewName_FailsArtistRequired (D6, unreachable)
- x UpdateSongAsync_NewArtistName_CreatesArtistInSameUnitOfWork ⇒ Update_AuthorToNewInlineArtist_MovesRowWithRealId (D4)
- x UpdateSongAsync_WithChangedArtistId_PersistsNewArtist ⇒ UpdateSongAsync_AfterPriorHydrationRead_PersistsChangedArtistWithoutThrowing (D4, BUG-067)
- x UpdateSongAsync_ChangedArtistWithDuplicateTitle_ReturnsFalse ⇒ SaveFromFormAsync_EditArtistChangedByIdIntoDuplicate_FailsAndChangesNothing (D4)
- x UpdateSongAsync_WithNullExternalIdentity_DoesNotOverwriteExistingIdentity ⇒ SaveFromForm_EditMode_RunsNoSongGuard_CallsUpdateWithNullIdentity (D1)
- x GetSongByIdAsync_ExistingId_ReturnsSongWithAllFields ⇒ merged SaveAsync_EditMode_AfterHydration_SendsAllStoredFields (D2, BUG-024)
- x UpdateSongAsync_WithLyrics_ReturnsSuccess, DeleteSongsAsync_ValidIds_ReturnsSuccess, GetPagedSongsForListAsync_ReturnsFromRepository, CreateSongWithUrlsAsync_EmptyUrlList_CreatesSongOnly (D3)
- x CreateSongWithUrlsAsync_DuplicateIdentity_ReturnsFalseAndPersistsNothing ⇒ SaveFromForm_SaveAsNewSongOnExactIdentity_RefusedAndNothingWritten (D1)
- x CreateSongWithUrlsAsync_NeitherArtistIdNorNewName_FailsArtistRequired ⇒ SaveFromForm_EmptyArtist_FailsArtistRequired (D1)
- x CreateSongWithUrlsAsync_ExternalIdentityHeldByAnotherSong_FailsWithMessage ⇒ SaveFromForm_NewArtistIdentityHeldNoDecision_RefusedBeforeArtistCreated_FailsWithFieldNone (D1)
- m ValidateTitleInput Empty, Whitespace, MaxLength250, 251Chars → ValidateTitleInput_Boundaries; both GetCharacterCounterInfo → one

#### SongServiceSaveFromFormTests
- x SaveFromForm_TypedArtistExactCollatedMatch_ReusesExistingNeverCreates, SaveFromForm_DeezerFilledArtistExactCollatedMatch_ReusesExisting ⇒ SaveFromFormAsync_ExistingArtistByExactNameWithoutImage_FillsArtistImage (D4)
- x SaveFromForm_TypedArtistPaddedCaseAccentVariant_ReusesExistingArtist ⇒ SaveFromFormAsync_EditArtistChangedByTypedNameIntoCollatedDuplicate_FailsAndChangesNothing (D4)
- x SaveAsync_MusicBrainzPick_StoresProviderAndMbid (D5)
- x SaveFromForm_CreateTypedDecision_CreatesNewArtistViaWritePath, SaveFromForm_NoArtistMatch_CreatesNewArtistInSameWrite ⇒ SaveFromForm_AddMode_NewInlineArtist_WritesDerivedRowWithRealId (D4)
- x SaveFromForm_ExactArtistKindWithoutId_FallsThroughToCreate, SaveFromForm_FuzzyArtistKindWithEmptyList_FallsThroughToCreate, SaveFromForm_ExactSongKindWithoutId_ProceedsToWrite, SaveFromForm_ExactDuplicateSongNotLoadable_TreatedAsNoMatchAndWrites (D6, cannot occur)
- x SaveFromForm_ArtistResolution_NeverReceivesSongExternalIdentity ⇒ SaveFromForm_NewArtistFromPick_CreatesArtistWithoutExternalId (D1)
- x SaveFromForm_FuzzyDuplicateSong_ReturnsSongChoiceNeededNotExact ⇒ SaveFromFormAsync_LongerTypedTitle_ListsStoredNearDuplicate (D4)
- x SaveFromForm_UseExistingArtistMissingRow_FailsOnArtistNotFound, SaveFromForm_ResolverExactArtistMissingRow_FailsOnArtistNotFound ⇒ SaveFromForm_PickedArtistMissingRow_FailsOnArtistNotFound (D1)
- x SaveFromForm_WriteReturnsFailureTuple_ReturnsFailedWithMessage ⇒ SaveFromForm_SaveAsNewSongOnExactIdentity_RefusedAndNothingWritten (D1)
- x SaveFromForm_IdentityHeldByAnotherSong_FailsWithMessage ⇒ SaveFromForm_NewArtistIdentityHeldNoDecision_RefusedBeforeArtistCreated_FailsWithFieldNone (D1)
- x SaveFromForm_NewArtistSaveAsNewSongIdentityHeld_CreatesArtistAndWritesNullIdentity ⇒ SaveFromForm_SaveAsNewSongIdentityHeld_WritesNewRowWithNullIdentity (D1)
- x SaveFromForm_Success_ReturnsSavedWithId ⇒ SaveFromFormAsync_EditArtistChangedWithoutDuplicate_RelinksTheSongInPlace (D1)
- x SaveFromForm_WritesOnlyThroughCreateOrUpdate (D2)
- m both TypedArtistNearDuplicate → SaveFromForm_TypedArtistNearDuplicate_ReturnsTopThreeAndTypedName

#### Other SongService files
- x UpdateSongAsync_DeezerSongOtherArtistIdOrNewName_Refused (ArtistFreeze, D6)
- x SaveFromForm_AddModeUseExistingArtist_StoresDeezerSongWithThatArtist ⇒ SaveFromForm_UseExistingDecision_SkipsArtistResolution_UsesId (ArtistFreeze, D1)
- x SaveFromForm_SaveAsNewSong_StoresNoIdentity ⇒ SaveFromForm_SaveAsNewSongIdentityHeld_WritesNewRowWithNullIdentity (ArtistFreeze, D1)
- x SaveFromForm_LocalOnlySongOtherArtist_Saved ⇒ SaveFromFormAsync_EditArtistChangedWithoutDuplicate_RelinksTheSongInPlace (ArtistFreeze, D4)
- x SaveFromForm_DeezerSongSameTitle_Saved ⇒ SaveFromForm_DeezerSongStoredArtistId_SavesWithoutArtistResolution (TitleFreeze, D1)
- x UpdateSongAsync_DeezerSongTitleChanged_Refused (TitleFreeze, D6)
- x SaveFromForm_LocalOnlySongTitleChanged_Saved ⇒ SaveFromFormAsync_EditImageNotChanged_KeepsTheStoredReference (TitleFreeze, D4)
- x SaveFromForm_SaveAsNewSongWithOtherTitle_CreatesSongWithTypedTitle ⇒ SaveFromForm_SaveAsNewSongIdentityHeld_WritesNewRowWithNullIdentity (TitleFreeze, D1)
- x EnsureLyricsAsync_Found_StoresLyricsWithOriginLyricsSource ⇒ EnsureLyricsAsync_Match_IsPersistedAndReadBack (D4)
- x EnsureLyricsAsync_NoMatch_StoresOriginNoneFoundAndReturnsNull ⇒ EnsureLyricsAsync_NoMatch_PersistsNoneFoundAndNeverAsksAgain (D4)
- x EnsureLyricsAsync_CancelledAfterTheAnswer_StillStores `!`, EnsureLyricsAsync_CancelledDuringTheLookup_RethrowsAndStoresNothing, EnsureLyricsAsync_LookupRunsOutsideAnyUnitOfWork, EnsureLyricsAsync_NoLyricsServiceRegistered_ReturnsNullWithoutARequest (D6)
- SongServiceLyricsOriginTests, KEEP ONLY SaveFromForm_AddLyricsEqualThePickLookup_OriginLyricsSource, SaveFromForm_EditLyricsChanged_OriginUser (D4; also check the stored text)
- x SaveFromForm_Failed_DoesNotEnqueue `!` (ArtistProfile, D6)
- SongServiceSaveFromFormPictureTests, KEEP ONLY SaveFromForm_AddWithLocalReference_StoresReferenceOnSong, SaveFromForm_AddWithMalformedReference_StoresNull, then merge them (D4, real-stack file proves the rest)
- WHOLE FILE SongServiceSaveFromFormImageTests (D4)
- m ArtistFreeze (4→1) SaveFromForm_RemoteSongArtistChange_Refused; TitleFreeze (2→1) SaveFromForm_RemoteSongTitleChange_Refused; ArtistProfile (5→1) SaveFromForm_EnqueuesPhotoLookupOnlyForNewLink; VideoInfo pending link (2→1, BUG-097)

#### Artist services
- WHOLE FILE ArtistServicePictureTests (D4 ⇒ SetArtistImageAsync_PersistsTheNormalisedReference, SetArtistImageAsync_UnknownId_FailsAndWritesNothing)
- ArtistResolutionServiceTests, KEEP ONLY ResolveAsync_FuzzyAboveThreshold_ReturnsFuzzyCandidates, ResolveAsync_FuzzyBelowThreshold_ReturnsNoMatch
- x Run_TwiceSameArtist_OneLookup ⇒ Enqueue_ReturnsBeforeLookupFinishes (D1)
- x ValidateNameInput_ValidName_ReturnsTrue ⇒ merged ValidateNameInput_Boundaries (ArtistService, D1)
- x CreateArtistAsync_ValidName_ReturnsSuccessAndEntity, CreateArtistAsync_ManualNoIdentity_FieldsStayNull (D3)
- x CreateArtistAsync_DuplicateName_ReturnsFalse ⇒ CreateSongWithUrlsAsync_NewArtistNameCollatedDuplicate_FailsAndWritesNothing (D4)
- x UpdateArtistAsync_ValidName_ReturnsSuccess ⇒ UpdateArtist_Rename_KeepsWikidataIdAndDecline (D1)
- x SetArtistImage_UploadAfterDecline_Saved ⇒ SetArtistImage_Upload_ClearsCredit (D1)
- x Delete_OwnerOfSongs_Refused ⇒ Delete_TwoOwners_NamesFirstInSelectionOrder (D1)
- x Delete_ArtistWithOnlyCatalogRows_Succeeds ⇒ Delete_CoverOnlyArtist_RowsGoneSongsKept (D4)
- x GetProfile_NoId_UsesAutomaticMatch ⇒ GetProfileForArtist_AutomaticMatch_StoresId (D1)
- x GetProfile_NoP18_NoPhotoKeepsDescription ⇒ GetProfile_Description_IsEnglishOrNone (D1)
- x ArtistProfile_Lookup_RequestsOnlyWikimediaHosts (D5)
- x LookupAndAdopt_ImportFails_ReturnsFalse, LookupAndAdopt_ConstraintViolation_ReturnsFalse, LookupAndAdopt_CallerCancels_Throws (D6)
- x GetProfileForArtist_IdUsedByOther_StoresNothing ⇒ LookupAndAdopt_IdUsedByOtherArtist_NoIdNoPhoto (D1)
- x SearchNameRemoteAsync_NameCollatedMatchOfLocal_Dropped ⇒ SearchNameRemote_NameInLibrary_NotRepeated (D1)
- x SearchNameRemoteAsync_OnlineButSearchThrows_StatusUnavailableNotOffline ⇒ SearchNameRemote_SearchThrows_Unavailable (D1)
- x SearchNameRemoteAsync_ZeroResults_StatusOk, SearchNameRemote_Offline_NoRequest ⇒ SearchNameRemoteAsync_ReadsNetworkStatusPerCall (D1)
- x SearchNameRemoteAsync_RemoteArtistSuggestion_HasNoImage ⇒ SearchNameRemote_Wikidata_ReturnsActsWithIdAndDescription (D1)
- ArtistSuggestionThresholdTests, KEEP ONLY the two AtMinimum tests (D1)
- m ArtistService ValidateNameInput (4→1), counter (2→1); ArtistProfile picture or declined (2→1), network or bad JSON (2→1)

#### Providers, sharing, suggestions, lyrics, catalog
- x both AddSongToCatalogAsync tests, all three RemoveSongFromCatalogAsync tests (CatalogService, D5, no app caller); GetPagedCatalogForArtistAsync_ReturnsRepositoryResult (D2)
- x SearchArtistsAsync_IsNotSupported_ReturnsEmptyWithoutCalling (ITunes, D5)
- x FetchLyricsAsync_429_ThrowsHttpRequestException ⇒ FetchLyricsAsync_500_ThrowsHttpRequestException (D1)
- x FetchLyricsAsync_200UnreadableBody_ThrowsJsonException, FetchLyricsAsync_CancelledToken_ThrowsOperationCanceledException (D3)
- WHOLE FILE MusicBrainzSuggestionServiceTests (D5)
- x Receive_NoSongFormOpen_NavigatesLikeFromSongsList ⇒ Receive_UnknownVideo_OpensAddFormAndKeepsLinkPending (SharedLinkInbox, D1)
- x Receive_EditFormAndUnknownVideo_NavigatesToNewAddFormWithLinkPending, Receive_NoUnsavedChanges_DoesNotAsk ⇒ Receive_UneditedEditFormAndOtherTarget_ResetsFormAndDeliversLink (D1)
- x Receive_BlankText_Ignored (D6)
- x ResolveTargetAsync_NoSameTitleAndArtist_AddMode, PrefillAsync_NeverCallsAProvider (SharedVideo, D6/D5)
- x PrefillAsync_OnlyNoise_EmptyTitle ⇒ the KaraokeTitleRulesTests cases (D4)
- x Score_BjorkBiork_AtLeast080, Score_SameInputCalledTwice_ReturnsSameValue, RankScore_Range_IsBetweenZeroAndOne (Similarity, D5/D3/D6)
- x ExtractVideoId_ValidFormats_ReturnsId, ExtractVideoId_InvalidFormats_ReturnsNull, the four ExtractVideoId round-trip property tests ⇒ YouTubeLinkRulesTests (D4/D6)
- x AddUrlAsync_ValidUrl_PersistsAndReturnsDto ⇒ AddUrlAsync_OEmbedAnswers_StoresTitleAndThumbnailOnTheRow (D1)
- x RemoveUrlAsync_UrlNotFound_ReturnsFalse, GetUrlsForSongAsync_NoUrls_ReturnsEmptyList (D6/D3)
- SongLyricsServiceTests, KEEP ONLY FindLyricsAsync_BlankTitleOrArtist_ReturnsNullWithoutProviderCall, FindLyricsAsync_NoMatchWithAlbumOrDuration_SecondAttemptHasTitleAndArtistOnly, FindLyricsAsync_TextOfExactlyMaxLength_IsKept; point them at LookupLyricsAsync in SongLyricsServiceLookupTests
- x ResolveAsync_AccentOnlyTitleDifference_ReturnsExactLocalMatchWithId, ResolveAsync_CaseOnlyTitleDifference_ReturnsExactLocalMatchWithId ⇒ the merged FindIdByTitleForArtistAsync test (D1)
- x ResolveAsync_ExactLocalLookup_UsesArtistAndTitleOnly ⇒ ResolveAsync_ExactLocalHit_ReturnsExactLocalMatch (D1)
- x ResolveAsync_LongTitle_PassesWholeTypedTitleToTrigramQuery ⇒ SaveFromFormAsync_LongerTypedTitle_ListsStoredNearDuplicate (D4, BUG-085; same survivor for the song FuzzyAboveThreshold test)
- x ResolveAsync_NoMatchAtAll_ReturnsNoMatch, ResolveAsync_BlankTitle_SkipsTrigramQuery (SongResolution, D1/D6)
- x SearchTitleRemoteAsync_TypoQuery_RanksDontCryFirstDespiteItunesOrder ⇒ RankRows_DontCrie_BareDontCryAboveDanceFloor (D4)
- x SearchTitleRemoteAsync_SameTitleAndArtistName_OneRow ⇒ SearchTitleRemoteAsync_SameTitleDifferentArtistName_TwoRows (D1)
- x SearchTitleRemoteAsync_RemoteRowWithoutDuration_DurationSecondsIsNull, SearchTitleLocalAsync_LocalRow_DurationSecondsIsNull (D3)
- SongSuggestionServiceGroupingTests, KEEP ONLY SearchTitleRemoteAsync_TwentyFiveRowsOfSixSongs_ShowsFive (D5)
- x SuggestionRow_LocalSong_UsesArtistPicture, SearchTitleLocalAsync_NoImages_RowImageIsNull ⇒ SongImageResolverTests (D4)
- x SearchTitleRemoteAsync_PromotedRow_CarriesStoredImagesNotDeezerImages ⇒ SearchTitleRemoteAsync_CollatedTitleArtistMatch_Promoted (D1)
- x SearchTitleLocalAsync_DonCry_DontCryFirst ⇒ merged RankScore_BestTitleFirst (D1)
- x SearchTitleLocalAsync_MakesNoProviderCall, SearchTitleRemoteAsync_OtherArtistSameTitle_StaysRemote, SearchTitleRemoteAsync_QueriesDeezerOnlyWithoutHint (D2)
- x SearchTitleRemoteAsync_ZeroResults_StatusOk, SearchTitleRemoteAsync_Offline_NoProviderCall_StatusOffline_LogsInformation ⇒ SearchTitleRemoteAsync_ReadsNetworkStatusPerCall (D1)
- x SearchTitleRemoteAsync_OnlineButProviderThrows_StatusUnavailableNotOffline ⇒ SearchTitleRemoteAsync_ProviderThrows_StatusUnavailable_LogsWarning (D1)
- x SearchTitleRemoteAsync_TakesAtMostFiveRemote ⇒ SearchTitleRemoteAsync_TwentyFiveRowsOfSixSongs_ShowsFive (D1)
- SongSuggestionThresholdTests, KEEP ONLY SearchTitleLocalAsync_TwoCharQuery_ReachesRepository (D1)
- x RankRows_TitleFit_RowWithUnmatchedTitleWordsRanksBelow, RankRows_TiesKeepItunesOrder ⇒ SongSuggestionITunesFixtureTests (D4)
- x RankRows_NeverAddsOrDropsRows, Evaluate_AddedIdDiffersOnlyInCase_ReturnsCanAdd, Evaluate_NewerAddressAfterPrevious_ReflectsOnlyTheNewerOne (D6)
- m ITunes rate limit (2→1); Lrclib no album (2→1), duration (2→1), no usable lyrics (3→1); lyrics lookup no usable text (3→1), maximum length into the Match test
- m SharedLinkInbox: other form (2→1), keep editing (3→1), leave (3→1), matching edit form (2→1)
- m Similarity: case and accent (3→1), empty or null (5→1), rank order (4→1); SongResolution threshold (2→1); WordsMatch (4→1)
- m suggestions: iTunes identity and image (2→1), album and duration (2→1), local mapping (2→1); Wikidata search (2→1); oEmbed success (2→1), failure (2→1)

#### Integration/Services
- x CreateSongAsync_WritesDerivedRow, CreateSongWithUrls_WritesDerivedRow ⇒ SaveFromForm_AddMode_WritesDerivedRow (D1)
- x Update_AuthorChange_OldDerivedRowMissing_StillWritesNew, Create_ValidationFails_NoCatalogRow (D6/D3)
- x Update_ArtistChoiceNeeded_CatalogUnchanged ⇒ merged SaveFromForm_TypedArtistNearDuplicate_ReturnsTopThreeAndTypedName (D1)
- x EnsureLyricsAsync_SecondCall_ReturnsStoredLyricsWithoutARequest ⇒ EnsureLyricsAsync_OutOfScopeSong_StartsNoLookup (D1)
- x UpdateSongAsync_SongAlreadyWrittenOnceInSession_PersistsWithoutThrowing ⇒ UpdateSongAsync_AfterPriorHydrationRead_PersistsChangedArtistWithoutThrowing (D1)
- x SearchTitleRemoteAsync_PopulatedLibrary_ReturnsMusicBrainzOptions ⇒ SearchTitleRemoteAsync_EmptyLibrary_ReturnsMusicBrainzOptionsWithOkStatus (D1)
- x GetArtistByIdAsync_ReadsTheStoredPictureOrNull (D3)

#### On hold (19, kept for now)
- Online-ID rules (14): what remains of ArtistFreeze (2), TitleFreeze (2), EnsureLyrics unit (4) and real-stack (2); SaveFromForm_NewArtistWithHeldIdentity_ReturnsSongChoiceNeededExact_CreatesNothing; SaveFromForm_NewArtistIdentityHeldNoDecision_RefusedBeforeArtistCreated_FailsWithFieldNone; SaveFromForm_SaveAsNewSongIdentityHeld_WritesNewRowWithNullIdentity; ResolveAsync_ExternalIdHit_ReturnsExactExternalMatch
- Artist picture from a song pick (5): two real-stack tests in the Image file, three in the Picture file

## D. Other services, repositories, migrations

#### Backup, build info, events, images, misc
- x GetHistoryAsync_ReturnsRecentBackups ⇒ GetRecentAsync_MultipleEntries_ReturnsOrderedByCreatedAtDesc (BackupServiceReadScope, D4)
- x HasRecentBackupAsync_RecentSnapshot_ReturnsTrue, HasRecentBackupAsync_NoSnapshot_ReturnsFalse (BackupServiceReadScope copies only; BackupServiceTests keeps its own, D1)
- x SuccessiveReads_ResolveDistinctAppDbContextInstances ⇒ ExecuteAsync_TwoOverlappingUnitsOfWork_SeeDistinctContexts (D1)
- x GetHistoryAsync_ReturnsRepositoryResult, GetPagedForListAsync_DelegatesToRepository_ReturnsItemsAndTotal (D2)
- x ReadDetails_FewerThanTenCommits, ReadDetails_SubjectWithSemicolonAndPercent_Verbatim ⇒ merged ReadDetails_ParsesEverySection (BuildInfo, D1)
- x ReadDetails_EmptyUncommitted_NotDirty ⇒ ToGroups_HidesEmptyGroups_LabelsWithCounts (D1)
- x ReadStatus_InProgressWithGate, ReadStatus_Done ⇒ ToGroups_WithStatus_AddsInProgressAndDone (D1)
- x ReadStatus_EmptyGate (D3)
- x DefaultGroupIndex_InProgressPresent_SelectsIt ⇒ DefaultGroupIndex_PrefersInProgressThenChanges (D1)
- x StartAsync_EmptyQueue_Succeeds ⇒ StartAsync_Created_SetsStartedAndActualStart_PromotesNobody (D1)
- x FinishAsync_StoresNoStats ⇒ FinishAsync_WhileSinging_MarksDoneWithDurationAndAppendsNoEntry (D1)
- WHOLE FILE ImageMaintenanceServiceTests ⇒ SweepOrphansAsync_PassesUnionOfSongArtistAndVenueReferencesAnd24Hours (D1)
- x SweepOrphansAsync_NoVenueReferences_SongAndArtistReferencesUnchanged ⇒ SweepOrphansAsync_PassesUnionOfSongArtistAndVenueReferencesAnd24Hours (D1)
- x ImportAsync_TwiceWithSameSource_GivesDistinctReferences, ImportAsync_CallsProcessorWithBothSizesAndQualities, ImportAsync_ExactlyLimit_Succeeds (D3)
- x ImportAsync_LargeSizeFails_RemovesEverythingWritten, ImportAsync_UnreadableStream_Fails ⇒ ImportAsync_ProcessorThrows_FailsWithMessageAndLeavesNoFile (D1)
- x ResolveDisplaySource_Local_UsesStoreRoot ⇒ merged local display source test (D4)
- x DeleteUnreferencedAsync_OldOrphan_IsDeleted ⇒ DeleteUnreferencedAsync_MixedFiles_DeletesOnlyOldOrphans (D1)
- WHOLE FILE ImageStoreVenueTests, after its three merges
- WHOLE FILE NextSingerAlertServiceTests (D5, service stays), NullWhatsNewServiceTests (D5)
- x MarkCurrentVersionSeen_StoresCurrentVersion ⇒ GetPendingReleaseAsync_FreshInstall_ReturnsNullAndStoresVersion (D1)
- m backup age (2→1, add a row over 24 h); BuildInfo ParseIdentity (3→1), ReadDetails (4→1), null or empty (3→1), default group (2→1)
- m CreateAsync invalid input (5→1); DeleteAsync refusals (2→1); PauseAsync_NotStarted_Fails → AnyMutationOnFinishedEvent_IsRejected
- m feedback valid (3→1), failure (2→1); ImageStore import by folder (3→1, keep the venue crop check), live references (2→1), mixed files (2→1)
- m RemoteImageFetcher null result (3→1); UserAgent (2→1); VersionCheck versions (4→1), store address (2→1), failures (2→1); WhatsNew nothing to show (3→1)

#### PersonService
- x DeletePersonsAsync_DoesNotIncrementParticipationsers (QueueGuard, D3)
- x GetPagedPersonsForListAsync_NoResults_ReturnsEmpty, DeletePersonsAsync_EmptyIds_ReturnsTrue (D3)
- x UpdatePersonAsync_InvalidName_ReturnsFalse ⇒ UpdatePersonAsync_DayWithoutMonth_ReturnsSelectBothAndDoesNotSave (D1)
- x UpdatePersonAsync_Valid_SavesAndReturnsTrue ⇒ UpdatePersonAsync_ValidBirthday_AssignsDayAndMonth (D1)
- x UpdatePersonAsync_NameOnlyRenameWithoutOtherNamesake_Saves ⇒ the merged namesake theory (D1)
- x UpdatePersonAsync_OwnIdentity_Passes ⇒ UpdatePersonAsync_OtherPersonHasIdentity_ReturnsDuplicateMessage (D1)
- x GetSameNamePersonsAsync_WithEmail_ExcludesIdentityMatch ⇒ GetSameNamePersonsAsync_MoreThanLimit_ListsThreeAndReportsTotal (D1)
- x GetSameNamePersonsAsync_NoSameName_ReturnsEmptyWithoutListQuery (D2)
- x DeletePersonsAsync_ValidIds_DeletesAndReturnsSuccess ⇒ DeletePersonsAsync_NoQueueHistory_Deletes (D1)
- m counter (2→1), ValidateNameInput (6→1), ValidateBirthday (9→1), ValidateEmail (3→1), create with namesake (3→1), update with namesake (2→1)

#### Queue services
- x GetEstimate_NowBeforeSingingStart_ClampsToNow (D6)
- x GetEstimate_RecomputedWithLaterNow_ReflectsRefresh, GetEstimate_DoesNotCountEntriesAFinishWouldAppend ⇒ GetEstimate_2Waiting1Singing_Average4Min_Singing1MinElapsed_ReturnsNowPlus11Min (D1)
- x AddSingerAsync_PersonWithRemovedRound2_GetsRound3 ⇒ GetMaxRoundAsync_CountsRemovedAndAbsent (D1)
- x AddSingerAsync_CapturesUndoAdd ⇒ UndoAdd_DeletesEntryClosesGap_PersonRemains (D2)
- x FinishSingerAsync_WithoutSong_Works ⇒ FinishSingerAsync_NextReady_ReturnsPromoted (D1)
- x FinishSingerAsync_CapturesUndoFinish_WithCreatedEntryId, MarkAbsentAsync_CapturesUndoAbsent, RemoveAsync_CapturesUndoRemove ⇒ UndoRemove_RestoresWaiting (D2; with the UndoFinish and UndoAbsentOfSinging round trips)
- x MoveAsync_CapturesUndoMove ⇒ UndoMove_RestoresPositionsAndReady (D2)
- x MoveAsync_PositionsStayContiguous ⇒ MoveAsync_ToIndex_ReordersWaitingContiguously_PersistsPositions (D1)
- x PromoteNextAsync_Promoted_ClearsUndoTarget ⇒ AddSinger_ThenPromoteNext_ThenUndo_IsRefused_AndSingingEntryRemains (D2)
- x MoveToEndOfNext3Async_ChainOfThreeNotReady_ReturnsNeedsReadyDecisionWithChangedCandidate ⇒ MoveToEndOfNext3Async_With5Waiting_MovesToPosition3_ResetsReady_ReEvaluatesNewFirst (D1)
- x MoveToEndOfNext3Async_SoleEntryOwnedByJustFinishedSinger_ReturnsNothingToMove ⇒ MoveToEndOfNext3Async_SingleWaitingNotReady_ReturnsNothingToMove_NoChange (D1)
- x MoveToEndOfNext3Async_ExtendsPreviousTrue_CapturesMoveWithExtendsPreviousTrue, MoveToEndOfNext3Async_Default_CapturesMoveAsNewUnit ⇒ FinishThenMoveToEndOfNext3_ExtendsPreviousTrue_IsOneUndoUnit (D2)
- x Snapshot_AfterAnyMutation_ReflectsNewCountsWithoutRefresh ⇒ Snapshot_Header_CountsWaitingDoneAbsent (D1)
- x SetSongAsync_DoesNotCaptureUndo_NorClearTarget ⇒ Capture_ReadyTickAndSongChangeAndLifecycle_DoNotReplaceOrClearTarget (D2)
- x FinishedSinger_NextRoundEntry_HasNoSong_PreviousSongStaysOnDone ⇒ FinishSingerAsync_Singing_MarksDoneWithDuration_AppendsRoundPlusOneWaiting_NoSong_NotReady (D1; first add that the Done entry keeps its song)
- x NewServiceInstance_CanUndoFalse, Clear_OnEventFinished_RemovesTarget, UndoService_ResolvesScopedRepositoriesPerCall_NoCaptiveDependency (D3/D2)
- x MoveToEndOfNext3_ExtendsPreviousFalse_IsItsOwnUnit ⇒ Capture_ReplacesEarlierTarget_OneLevel (D1)
- x FinishThenCancelReadyCheck_UndoRevertsOnlyFinish ⇒ UndoFinish_RestoresSingingTimerAndDeletesAppendedEntry_AndRevertsPromotion (D1)
- m AddNewSingerAsync (2→1); MarkAbsentAsync_WaitingRow (2→1); MoveAsync at the ends (2→1); PromoteNextAsync_NeedsReadyDecision_DoesNotClearUndoTarget → the FirstNotReady test; snapshot header (3→1); SetSongAsync (3→1); undo while paused (2→1)

#### VenueService, VenueMapper
- x ToListDto_NullImage_LeavesImageUrlNull, ToListDto_PartialAddress_SkipsBlankPart, ToListDto_EmptyAddress_SummaryIsNull ⇒ merged VenueAddressRules Summary test (D3/D4)
- x ValidateNameInput_Name60Characters_IsValid, ValidateNameInput_Name61Characters_IsRefusedWithMaximum60, SaveVenueAsync_Name60Characters_IsSaved ⇒ merged venue name theory (D1)
- x SaveVenueAsync_StreetWithoutCity_RefusedOnCity, SaveVenueAsync_PostalCode21Characters_RefusedOnPostalCode, ValidateAddressInput_WhiteSpaceOnlyFields_AreValid, ValidateAddressInput_BlankStreetWithCity_IsRefusedOnStreetAddress ⇒ Validate_OneCharacterOverMaximum and the merged required-fields test (D4)
- x SaveVenueAsync_InvalidAddressAndDuplicateName_ReportsAddressFirst (D3)
- x SaveVenueAsync_AddMode_MalformedImageReference_IsStoredAsNull ⇒ merged ImageReference Normalize test (D4)
- x SaveVenueAsync_AddMode_OneCoordinateMissing_BothStoredAsNull, SaveVenueAsync_AddMode_LatitudeOutOfRange_BothStoredAsNull ⇒ merged NormalizeCoordinates test (D4)
- x SaveVenueAsync_AddMode_SameNameAtAnotherAddress_IsSaved, SaveVenueAsync_AddMode_SameAddressUnderAnotherName_IsSaved ⇒ merged "not duplicate" theory in VenueRepositoryAddressTests (D4)
- x SaveVenueAsync_EditMode_OwnNameAndAddress_IsAccepted, SaveVenueAsync_EditMode_PairCheckExcludesOwnId, SaveVenueAsync_EditMode_NoOtherVenueWithPair_IsSaved, SaveVenueAsync_EditMode_FailedSave_WritesNothing ⇒ SaveVenueAsync_EditMode_OtherVenuePairExists_RefusedOnNameWithAddressMessage (D1)
- x UpdateVenueAsync_ByName_LeavesOtherColumnsAsStored (D5)
- x GetCharacterCounterInfo_AtMaxLength30_IsNotError, GetCharacterCounterInfo_OverMaxLength_IsError ⇒ merged counter theory (VenueService, D1; add a 61 row)
- x CreateVenueAsync_NameTooLong_ReturnsFalse, CreateVenueAsync_DuplicateName_ReturnsFalse, CreateVenueAsync_ValidName_ReturnsSuccess, UpdateVenueAsync_VenueNotFound_ReturnsFalse, UpdateVenueAsync_DuplicateName_ReturnsFalse, UpdateVenueAsync_NameAndStoredAddressPairExists_RefusedWithAddressMessage, UpdateVenueAsync_ValidUpdate_ReturnsSuccess (D5, no app caller)
- x DeleteVenuesAsync_EmptyList_ReturnsFalse (D3)
- m VenueMapper (2→1); counter (5→1); add mode stored values (4→1); edit mode stored values (3→1); edit mode image (3→1); venue name (4→1)

#### Places
- x ToPlace_EmptyAddress_SixNullFieldsNameAndCoordinatesKept (D3)
- x ToPlace_AccentsAndCaseKept ⇒ ToPlace_CommaCountryBrazil_BuildsRoadCommaNumber (D1)
- x SearchAsync_ElementWithUnparsableCoordinates_IsSkipped ⇒ ReverseAsync_Http200WithoutUsableCoordinates_ReturnsNull (D1)
- x SearchAsync_EmptyArray_ReturnsEmptyList, ToPlace_NoPictureTags_GivesEmptyPictureSource (D3)
- x SearchAsync_NonSuccessStatus_ThrowsHttpRequestException ⇒ ReverseAsync_NonSuccessStatus_ThrowsHttpRequestException (D1)
- x ReverseAsync_CallerCancelled_PropagatesOperationCanceled ⇒ ReverseAsync_CallerCancelled_ThrowsOperationCanceled (D1)
- x ReverseAsync_SendsExtratagsParameter, SearchAsync_SendsExtratagsParameter ⇒ the exact-address tests in NominatimGeocodingProviderTests (D1)
- x ReverseAsync_NoExtratagsMember_GivesEmptyExtraTags ⇒ ReverseAsync_Http200Realistic_MapsEveryField (D1)
- x RunAsync_IdenticalCallQueuedWhileFirstInFlight_SendsOnce, RunAsync_101DistinctKeys_OldestAnswerIsEvicted, RunAsync_CancelledWhileWaitingForTurn_ThrowsAndDoesNotSend (D6)
- x ReverseAsync_SamePointTwice_CallsProviderOnce, SearchAsync_SameTextTwice_CallsProviderOnce ⇒ RunAsync_SameKeyTwice_SendsOnce (D1)
- x SearchAsync_EmptyAnswer_ReturnsFoundWithNoPlaces ⇒ SearchAsync_ThreeCharacters_SearchesTrimmedTextWithLimitFive (D1)
- x ResolveAsync_CommonsFileOnly_ReturnsCommonsFilePathWithoutRequest, ResolveAsync_ImageAddressOnly_ReturnsTheAddressWithoutRequest ⇒ the merged fallback theory (D1)
- m address mapper: street (9→1), line 2, city and region (6→1), name (4→1), cut to maximum (4→1), one-line address (5→1)
- m provider (2→1, 2→1); picture source (3→1, 2→1, 2→1); place lookup empty address (2→1); venue picture (2→1, 2→1, 3→1)

#### Repositories
- x SearchByNameAsync_NoCatalogNoImage_ReturnsZeroAndNull (ArtistListItemProjection, D3)
- x SearchNameCandidatesAsync_RespectsTake (D3), SearchNameCandidatesAsync_IndexMissing_ReturnsEmptyAndPrefixStillWorks `!` (D6)
- x SearchNameCandidatesAsync_AfterRename_ReflectsNewName ⇒ ArtistRenameViaEf_UpdatesSongSearchAndArtistSearch (D1)
- x AddAsync_ValidArtist_PersistedAndReturnedById, GetByExternalIdAsync_UnknownId_ReturnsNull, GetByNamesCollatedAsync_NoMatches_ReturnsEmpty (D3)
- x UpdateAsync_ChangeName_Persisted, GetPagedAsync_ExplicitNoTracking_DoesNotPollutTracker_AndUpdateSucceeds ⇒ UpdateAsync_DetachedInstance_Updates (D1, BUG-018)
- x AddAsync_ValidEntry_PersistedAndReturnedByGetRecent ⇒ GetRecentAsync_MultipleEntries_ReturnsOrderedByCreatedAtDesc (D1)
- x ExistsAsync_NonExistent_ReturnsFalse ⇒ RemoveAsync_ExistingEntry_ExistsReturnsFalse (Catalog, D1)
- x AddAsync_NewEntry_ExistsReturnsTrue ⇒ RemoveCoversAsync_MixedList_RemovesCoversKeepsDerived (Catalog, D1)
- x CountByArtistAsync_TwoEntries_ReturnsTwo (Catalog, D5, no app caller)
- x SongRepository_GetLocalImageReferencesAsync_IgnoresArtistReferences, ArtistRepository_GetLocalImageReferencesAsync_EmptyDatabase_ReturnsEmpty (D3)
- x ArtistName_TrimmedOnWrite_StillMatchesCaseInsensitiveQuery ⇒ merged trimming theory (D1)
- x IdentityIndex_ExistsInSqliteMasterAfterMigrate, EmailOrBirthdayCheck_DroppedAfterMigrate_TableSqlHasNoCheck, IdentityIndex_NameOnlyRow_IsAccepted ⇒ merged identity "rejected" theory (D1)
- x AddAsync_ValidPerson_PersistedAndReturnedById, SaveChanges_ValidBirthday_RoundTripsDayAndMonth (D3)
- x SearchByNameStartsWithAsync_CaseInsensitive_FindsMatch ⇒ SearchByNameStartsWithAsync_QueryWithoutAccents_FindsAccentedPerson (D1)
- x SearchByNameOrEmailAsync_SearchByEmail_FindsMatch (D5, no app caller)
- x AddAsync_SameNameDifferentEmail_AllowsDuplicate ⇒ IdentityIndex_SameNameDifferentEmail_IsAllowed (D1)
- x AddAsync_NullEmailMultipleTimes_AllowsMultipleNulls ⇒ GetByEventAsync_ReturnsPositionOrder (D1)
- x UpdateRangeAsync_SetsModifiedAt, PickVideoIdAsync_DoesNotWrite_PlayCountOrLastUsedAt (QueueEntry, D3)
- QueueModelConfigurationTests, KEEP ONLY QueueEntry_SongFk_IsSetNull, QueueEntry_ActiveUniqueIndex_FilterCoversWaitingAndSinging
- x GetBySongIdAsync_AfterAdd_ReturnsUrl ⇒ IncrementPlayCountAsync_IncrementsByOne (D1)
- x GetPagedAsync_NeitherHasImage_RowImageIsNull, GetPagedAsync_QueryMatchesNothing_ReturnsEmptyAndZeroCount, SearchTitleCandidatesAsync_PrefixPath_CarriesImageUrlsAndNullSongImage (D3)
- x SearchTitleCandidatesForArtistAsync_RespectsArtistScopeAndTake, SearchTitleCandidatesForArtistAsync_UnrelatedTitle_ReturnsEmpty ⇒ SearchTitleCandidatesForArtistAsync_TypoInFirstWord_FindsStoredTitleAndExcludesUnrelated (D1)
- x GetPagedAsync_SearchRow_UsesArtistImageWhenSongHasNone ⇒ merged list picture test (D1)
- x BuildTrigramMatch_DontCry_ReturnsQuotedWindowsOred, BuildTrigramMatch_NoWordOfThreeChars_ReturnsNull, BuildTrigramMatch_QuoteInWord_IsDoubled ⇒ merged search theory and the FtsSyntaxCharacters theory (D2)
- x SearchTitleCandidatesAsync_RespectsTake, LongTitle250Chars_FoundByExactAndTrigramSearch (D3), SearchTitleCandidatesAsync_IndexMissing_ReturnsEmptyAndPrefixStillWorks `!` (D6)
- x FindByTitleAndArtistNamesAsync_CollatedPair_Returns ⇒ FindByTitleAndArtistNamesAsync_TitleWithExtraText_MatchesOnlyItsOwnRow (D1)
- x AddAsync_ValidSong_PersistedAndReturnedById, UpdateAsync_ChangeTitle_Persisted, AddAsync_ValidSong_HasLyricsField, and the song copy of GetByExternalIdAsync_UnknownId_ReturnsNull (SongRepository, D3)
- x GetPagedAsync_WithQuery_FiltersResults, GetPagedAsync_CaseInsensitive_FindsMatch, GetPagedAsync_QueryWithoutAccents_FindsAccentedSong ⇒ SongRepositoryListSearchTests (SongRepository only, D1; they test the fallback, not the real search)
- x ExistsByTitleForArtistAsync_NewTitle_ReturnsFalse, ExistsByTitleForArtistAsync_ExistingTitle_ReturnsTrue, ExistsByTitleForArtistAsync_ExcludeSelf_ReturnsFalse, ExistsByTitleForArtistAsync_SameTitleDifferentArtist_ReturnsFalse, AddAsync_DuplicateTitleForSameArtist_ThrowsDbUpdateException ⇒ SongRepositoryResolutionTests (D1)
- x AddAsync_SameTitleDifferentArtist_Succeeds ⇒ GetPagedAsync_FullTextQuery_OrdersByRankThenTitleLengthThenId (D1)
- x DeleteAsync_ExistingSong_Removed, DeleteAsync_MultipleSongs_AllRemoved ⇒ DeleteAsync_Song_RemovesDerivedAndCoverCatalogRows (D1)
- x AddAsync_CatalogEntry_LinksArtistAndSong ⇒ CatalogRepositoryTests (D1)
- x GetByTitlesCollatedAsync_AccentAndCaseVariants_ResolvesInOneQuery, GetByTitlesCollatedAsync_NoMatches_ReturnsEmpty (D5, no app caller)
- x GetByIdsWithHasEventsAsync_VenueWithQueueEvent_ReturnsEventCountOne ⇒ VenueDeleteWithEventTests (D1)
- x LegacyTables_AreDropped (D5)
- x NameAndAddressExistsAsync_NullLine2OnBothSides_ReturnsTrue, NameAndAddressExistsAsync_SameNameAndSixFields_ReturnsTrue ⇒ NameAndAddressExistsAsync_DifferentLetterCaseAndAccents_ReturnsTrue (D1)
- x NameAndAddressExistsAsync_SameNameAddressless_OtherNameAddressless_ReturnsFalse ⇒ NameAndAddressExistsAsync_SameAddressOtherName_ReturnsFalse (D1)
- x AddAsync_ValidVenue_PersistedAndReturnedById, GetPagedWithEventInfoAsync_EmptyDb_ReturnsZeroTotal (D3)
- x GetByNameAsync_ExistingName_ReturnsVenue, GetByNameAsync_UnknownName_ReturnsNull, SearchByNameStartsWithAsync_AccentInsensitive_FindsMatch (Venue, D5, no app caller)
- m Artist: list image (2→1), search (4→1), sort and page 2 (2→1), query variants (3→1), prefix (2→1), ExistsByName (3→1), deletes (2→1)
- m Backup (2→1); Catalog paged (2→1), IsDerived (3→1), RemoveCovers (4→1); Event name check (2→1); trimming (3→1); identity rejected (3→1)
- m Person: half birthday (2→1), IsEmailTaken (3→1), IdentityExists (2→1), same-name count (2→1); QueueEntry AnyForPerson (2→1)
- m karaoke link cascade → DeleteAsync_Song_RemovesDerivedAndCoverCatalogRows
- m Song: list picture (4→1), catalog picture (2→1), artist trigram (3→1, BUG-085), short query (4→1), order (2→1), paging (2→1), ExistsByTitle (3→1), search (5→1), sort and page 2 (2→1), FindIdByTitle (3→1), ExistsByExternalIdentity (3→1), search hit images (5→1)
- m Venue: duplicates (2→1), not duplicates (5→1), excluded id (2→1), sort and page 2 (2→1), searches (5→1)

#### Migrations (one condensed test stays for every migration that moves user data)
- x Up_DropsReleaseMbid, Up_AddsPhotoColumnsWithDefaults, Up_KeepsSongSearchTriggers, Down_KeepsSongSearchTriggers (ArtistPhotoCredit, D3/D1/D5)
- x Backfill_SecondApply_InsertsNothing (CatalogBackfill, D6)
- WHOLE FILE ImageUrlMigrationTests, VenueProfileMigrationTests (D3, they only add columns)
- LyricsOriginMigrationTests, KEEP ONLY LyricsOrigin_EachValueRoundTrips; move it to SongRepositoryTests
- x Migration_DropsOldColumnAndIndex (D3), Migration_CheckConstraint_RejectsDayWithoutMonth ⇒ merged half-birthday theory (D4)
- x M2_Up_AddsColumns_AndDropsPerformanceDurationMinutes (D3), DoneAndNextRoundWaiting_ForSamePerson_Coexist ⇒ UndoFinish_RestoresSingingTimerAndDeletesAppendedEntry_AndRevertsPromotion (D1)
- x Up_DropsVersionAndFeaturedArtistsColumns, Up_ThreeColumnIndexIsGone, Down_IsRegisteredAsTheNewMigration (RemoveSongVersion, D3)
- x Up_UniqueTwoColumnIdentityIndex_UsesCollatedTitle ⇒ DuplicateTitleForArtist_ThrowsDbUpdateException (D1)
- x Up_KeepsExternalIdentityIndexAndSearchTriggers ⇒ FullMigrate_AllSevenFtsTriggersExist (D1)
- x Down_RestoresEmptyColumnsAndThreeColumnIndex_DoesNotUndoRenames (D5)
- x M1_DropsHasManualEditsFromSongsAndArtists, M2_IndexName_IsComposite (SongMigration, D3)
- x M1_TableRebuild_KeepsUniqueCollatedIndexes ⇒ AddAsync_DuplicateName_ThrowsDbUpdateException (D1; change it to a case variant)
- x M2_NullIdentities_AllowMany, M3_Down_DropsTablesAndTriggers (D1/D5)
- x FullMigrate_CreatesSongSearchAndArtistSearch ⇒ M3_Backfill_OneRowPerSongAndArtist (D1)
- x SongInsertViaEf_AddsSongSearchRow ⇒ SongTitleUpdateViaEf_ReplacesSongSearchRow (D1)
- x ArtistInsertViaEf_AddsArtistSearchRow ⇒ the merged artist search theory (D1)
- m ArtistPhotoCredit (3→1); CatalogBackfill (3→1); ClearDeezer (3→1); birthday formats (3→1, BUG-090 test stays); queue delete (2→1); RemoveSongVersion renames (7→1)
