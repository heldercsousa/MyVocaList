namespace MyVocaList.UI.Services;

public interface INavigationService
{
    Task GoBackAsync();

    /// <summary>Navigates to a Shell route (absolute or relative, query string allowed).</summary>
    Task GoToAsync(string route);

    /// <summary>
    /// Pushes a top-level menu page (a key of <c>NavigationConfig.PageTypes</c>) on top of the current stack,
    /// applying the optional query (<c>?key=value&amp;...</c>) before the page appears. Use for sub-pages that
    /// must keep the Shell root (and therefore the exit confirmation and back behaviour) intact.
    /// </summary>
    Task PushAsync(string route);

    /// <summary>Pops the page that was pushed with <see cref="PushAsync"/>.</summary>
    Task PopAsync();

    /// <summary>Closes the Shell flyout menu.</summary>
    void CloseFlyout();

    /// <summary>The forms in the current stack that have unsaved changes, topmost first.</summary>
    IReadOnlyList<IUnsavedChangesForm> GetChangedForms();

    /// <summary>Pops the pages above the page of <paramref name="form"/>, bringing it to the top.</summary>
    Task PopToAsync(IUnsavedChangesForm form);

    /// <summary>Pops every page above the Shell root.</summary>
    Task PopToRootAsync();
}
