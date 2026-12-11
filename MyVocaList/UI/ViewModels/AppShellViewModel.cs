using CommunityToolkit.Mvvm.Messaging;
using MyVocaList.UI.Messages;

namespace MyVocaList.UI.ViewModels;

/// <summary>
/// Provides menu structure and navigation for the AppShell flyout.
/// </summary>
public class AppShellViewModel : ViewModelBase
{
    private readonly INavigationService _navigationService;
    private readonly IWhatsNewService _whatsNewService;
    private readonly IVersionCheckService _versionCheckService;

    public string AppTitle => AppInfo.Name;

    public string AppDescription => NavigationConfig.AppDescription;

    public List<MenuGroup> MenuGroups { get; }

    public IAsyncRelayCommand<string> NavigateCommand { get; }

    /// <summary>Raised when the user requests to exit the app (menu item or back at root).</summary>
    public event Action? ExitRequested;

    public AppShellViewModel(
        INavigationService navigationService,
        IWhatsNewService whatsNewService,
        IVersionCheckService versionCheckService)
    {
        _navigationService = navigationService;
        _whatsNewService = whatsNewService;
        _versionCheckService = versionCheckService;
        NavigateCommand = new AsyncRelayCommand<string>(route => NavigateAsync(route!));
        MenuGroups = NavigationConfig.BuildMenuGroups(NavigateCommand);
    }

    /// <summary>
    /// Runs startup checks (What's New + version check) and sends messages to trigger UI responses.
    /// Called once from AppShell after initialization.
    /// </summary>
    public async Task InitializeAsync(CancellationToken ct = default)
    {
        var entry = await _whatsNewService.GetPendingReleaseAsync(ct);
        if (entry is not null)
            WeakReferenceMessenger.Default.Send(new ShowWhatsNewMessage(entry));

        var updateResult = await _versionCheckService.CheckForUpdatesAsync(ct);
        if (updateResult.IsUpdateRequired)
            WeakReferenceMessenger.Default.Send(new ShowUpdateRequiredMessage(updateResult));
        else if (updateResult.IsUpdateAvailable)
            WeakReferenceMessenger.Default.Send(new ShowUpdateAvailableMessage(updateResult));
    }

    private async Task NavigateAsync(string route)
    {
        _navigationService.CloseFlyout();

        if (route == Routes.Exit)
        {
            if (!await ConfirmDiscardChangesAsync()) return;
            await _navigationService.PopToRootAsync();
            ExitRequested?.Invoke();
            return;
        }

        // BUG-086 round 3: flyout pages and in-app sub-pages share one push mechanism (INavigationService.PushAsync).
        await _navigationService.PushAsync(route);
    }

    /// <summary>Asks about each changed form before Exit discards it (REQ-GUARD-08).</summary>
    /// <returns>False when the user chose to keep editing; that form is then on top.</returns>
    private async Task<bool> ConfirmDiscardChangesAsync()
    {
        // Topmost first, so only unchanged or already discarded pages are popped to reach the next one.
        foreach (var form in _navigationService.GetChangedForms())
        {
            await _navigationService.PopToAsync(form);
            if (!await form.ConfirmLeaveAsync()) return false;
        }

        return true;
    }
}
