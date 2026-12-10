using Foundation;
using WebKit;

namespace MyVocaList.UI.Pages.Songs;

// Written, not verified: no iOS device.
public partial class YouTubeSearchPage
{
    private IDisposable? _urlObserver;

    partial void AttachPlatformHooks()
    {
        DetachPlatformHooks();

        if (webView.Handler?.PlatformView is not WKWebView platformView)
            return;

        _urlObserver = platformView.AddObserver("URL", NSKeyValueObservingOptions.New,
            _ => _viewModel.OnAddressChanged(platformView.Url?.AbsoluteString));
        webView.Navigating += OnWebViewNavigating;
        webView.Navigated += OnWebViewNavigated;
    }

    partial void DetachPlatformHooks()
    {
        _urlObserver?.Dispose();
        _urlObserver = null;
        webView.Navigating -= OnWebViewNavigating;
        webView.Navigated -= OnWebViewNavigated;
    }

    private void OnWebViewNavigating(object? sender, WebNavigatingEventArgs e)
        => e.Cancel = _viewModel.IsBlockedLink(e.Url);

    private void OnWebViewNavigated(object? sender, WebNavigatedEventArgs e)
    {
        if (e.Result is WebNavigationResult.Failure or WebNavigationResult.Timeout)
            _viewModel.OnLoadFailed();
    }
}
