using Android.Webkit;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using AndroidWebView = Android.Webkit.WebView;

namespace MyVocaList.UI.Pages.Songs;

public partial class YouTubeSearchPage
{
    partial void AttachPlatformHooks()
    {
        if (webView.Handler is WebViewHandler handler)
            handler.PlatformView.SetWebViewClient(new SearchWebViewClient(handler, _viewModel));
    }

    // The native web view knows YouTube's in-page history; MAUI's CanGoBack does not here.
    partial void GoBackInWeb(ref bool handled)
    {
        if (webView.Handler?.PlatformView is AndroidWebView platformView && platformView.CanGoBack())
        {
            platformView.GoBack();
            handled = true;
        }
    }

    private sealed class SearchWebViewClient(WebViewHandler handler, YouTubeSearchViewModel viewModel)
        : MauiWebViewClient(handler)
    {
        // Fires also for the address changes YouTube makes without loading a page.
        public override void DoUpdateVisitedHistory(AndroidWebView? view, string? url, bool isReload)
        {
            base.DoUpdateVisitedHistory(view, url, isReload);
            viewModel.OnAddressChanged(url);
        }

        public override bool ShouldOverrideUrlLoading(AndroidWebView? view, IWebResourceRequest? request)
            => viewModel.IsBlockedLink(request?.Url?.ToString()) || base.ShouldOverrideUrlLoading(view, request);

        public override void OnReceivedError(AndroidWebView? view, IWebResourceRequest? request, WebResourceError? error)
        {
            base.OnReceivedError(view, request, error);

            // A failed image or script inside a page that loaded is not a load failure.
            if (request?.IsForMainFrame == true)
                viewModel.OnLoadFailed();
        }
    }
}
