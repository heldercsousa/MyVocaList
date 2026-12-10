namespace MyVocaList.UI.Pages.Songs;

/// <summary>
/// "Find videos": YouTube's mobile search in a web view with an "Add to song" bar (REQ-YTS-02..09).
/// The code-behind only connects the web view to <see cref="YouTubeSearchViewModel"/>; the platform parts
/// report address changes and block links that leave the app. No script is injected and no content is read.
/// </summary>
public partial class YouTubeSearchPage : ContentPage
{
    private readonly YouTubeSearchViewModel _viewModel;
    private bool _isWebViewReady;

    public YouTubeSearchPage(YouTubeSearchViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;

        // The top-bar arrow leaves at once (REQ-YTS-07). Without a Command it reaches OnBackButtonPressed
        // and walks the web history; Android hardware Back does not run this Command.
        Shell.SetBackButtonBehavior(this, new BackButtonBehavior
        {
            Command = new Command(async () => await Shell.Current.GoToAsync(".."))
        });

        _viewModel.LoadRequested += OnLoadRequested;
        webView.HandlerChanged += OnWebViewHandlerChanged;
        Unloaded += OnUnloaded;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Start();
    }

    // Android Back goes back inside the web page first (REQ-YTS-07).
    protected override bool OnBackButtonPressed()
    {
        var handled = false;
        if (!_viewModel.IsLoadFailed)
            GoBackInWeb(ref handled);

        return handled || base.OnBackButtonPressed();
    }

    private void OnWebViewHandlerChanged(object? sender, EventArgs e)
    {
        if (webView.Handler is null)
            return;

        // Hooks go on before the first load, so no address change is missed.
        AttachPlatformHooks();
        _isWebViewReady = true;

        if (_viewModel.RequestedUrl is { } url)
            Load(url);
    }

    private void OnLoadRequested(object? sender, string url)
    {
        if (_isWebViewReady)
            Load(url);
    }

    private void Load(string url) => webView.Source = new UrlWebViewSource { Url = url };

    private void OnUnloaded(object? sender, EventArgs e)
    {
        Unloaded -= OnUnloaded;
        webView.HandlerChanged -= OnWebViewHandlerChanged;
        _viewModel.LoadRequested -= OnLoadRequested;
        DetachPlatformHooks();

        // Stops a video that is still playing.
        Load("about:blank");
    }

    partial void AttachPlatformHooks();

    partial void DetachPlatformHooks();

    partial void GoBackInWeb(ref bool handled);
}
