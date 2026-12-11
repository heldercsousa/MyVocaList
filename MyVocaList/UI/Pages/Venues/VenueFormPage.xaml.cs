namespace MyVocaList.UI.Pages.Venues;

public partial class VenueFormPage : ContentPage
{
    private VenueFormViewModel ViewModel => (VenueFormViewModel)BindingContext;

    public VenueFormPage(VenueFormViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        Shell.SetBackButtonBehavior(this, new BackButtonBehavior { Command = new Command(LeaveByBack) });
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        nameEdit.Focus();
    }

    protected override bool OnBackButtonPressed()
    {
        if (ViewModel.IsLeaveSheetVisible)
        {
            ViewModel.KeepEditingCommand.Execute(null);   // REQ-GUARD-05: Back on the question = keep editing
            return true;
        }

        LeaveByBack();
        return true;
    }

    // REQ-GUARD-04/06: the top-bar arrow and Android Back leave the same way as Cancel (asks only when changed).
    private void LeaveByBack()
    {
        if (ViewModel.CancelCommand.CanExecute(null))
            ViewModel.CancelCommand.Execute(null);
    }

    // Bridges the MAUI Unfocused (blur) event to the ViewModel's validation command.
    private void OnNameUnfocused(object sender, FocusEventArgs e) =>
        ViewModel.ValidateNameCommand.Execute(null);
}
