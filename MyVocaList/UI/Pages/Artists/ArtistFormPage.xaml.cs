namespace MyVocaList.UI.Pages.Artists;

public partial class ArtistFormPage : ContentPage
{
    private readonly ArtistFormViewModel _viewModel;

    public ArtistFormPage(ArtistFormViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        // REQ-GUARD-04: close the keyboard before the leave question opens, or it covers the sheet. Every path that
        // asks sets this flag; subscribed before BindingContext so it runs ahead of the sheet's binding.
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ArtistFormViewModel.IsLeaveSheetVisible) && viewModel.IsLeaveSheetVisible)
                SoftKeyboard.Dismiss(this);
        };
        BindingContext = _viewModel;
        Shell.SetBackButtonBehavior(this, new BackButtonBehavior { Command = new Command(LeaveByBack) });
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Shell has finished applying [QueryProperty] values for this navigation by the time
        // OnAppearing runs — end the hydration window so subsequent edits are tracked as dirty.
        _viewModel.CompleteHydration();

        // Focus the name field only in create mode, and only while it shows its editor: a defined Name
        // shows as text (REQ-PIC-25) and opens by a tap. Blur validation is bound in XAML
        // (BlurWithoutPickCommand → ValidateNameCommand).
        if (!_viewModel.IsEditMode && nameTapToEdit.IsEditorVisible)
            nameField.FocusEditor();
    }

    // Android Back does not close an SfBottomSheet: Back on the leave question = keep editing (REQ-GUARD-05).
    protected override bool OnBackButtonPressed()
    {
        if (_viewModel.IsLeaveSheetVisible)
        {
            _viewModel.KeepEditingCommand.Execute(null);
            return true;
        }

        LeaveByBack();
        return true;
    }

    // REQ-GUARD-04/06: the top-bar arrow and Android Back leave the same way as Cancel (asks only when changed).
    private void LeaveByBack()
    {
        if (_viewModel.CancelCommand.CanExecute(null))
            _viewModel.CancelCommand.Execute(null);
    }

    private async void OnViewLicenseTapped(object sender, TappedEventArgs e)
    {
        if (!string.IsNullOrEmpty(_viewModel.PhotoLicenseUrl))
            await Launcher.OpenAsync(_viewModel.PhotoLicenseUrl);
    }
}
