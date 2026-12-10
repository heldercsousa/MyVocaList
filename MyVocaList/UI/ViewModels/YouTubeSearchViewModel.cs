using CommunityToolkit.Mvvm.Messaging;
using MyVocaList.Domain.Rules;
using MyVocaList.UI.Messages;

namespace MyVocaList.UI.ViewModels;

/// <summary>
/// State of the "Find videos" page (REQ-YTS-02..09). It knows nothing about songs: the caller passes a request id,
/// the starting search text and the ids already linked or pending, and receives one
/// <see cref="YouTubeVideoPickedMessage"/> per "Add to song" tap. Only the page address is read.
/// </summary>
[QueryProperty(nameof(RequestId), "requestId")]
[QueryProperty(nameof(SearchText), "q")]
[QueryProperty(nameof(AddedIdsRaw), "added")]
public sealed partial class YouTubeSearchViewModel : ViewModelBase
{
    private const string AddText = "Add to song";
    private const string AddedText = "Added";

    private readonly IYouTubeAddressService _addresses;
    private readonly INetworkStatus _network;
    private readonly IMessenger _messenger;
    private readonly IYouTubeOEmbedClient _oEmbed;
    private readonly HashSet<string> _addedVideoIds = new(StringComparer.Ordinal);

    private string? _address;
    private string? _videoId;
    private bool _started;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBarVisible))]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    private bool _isLoadFailed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBarVisible))]
    [NotifyPropertyChangedFor(nameof(AddButtonText))]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    private YouTubeAddressStatus _status;

    /// <summary>YouTube refuses the open video's details, so it may not play inside the app (REQ-YTS-05).</summary>
    [ObservableProperty]
    private bool _isEmbedRefused;

    public YouTubeSearchViewModel(
        IYouTubeAddressService addresses, INetworkStatus network, IMessenger messenger, IYouTubeOEmbedClient oEmbed)
    {
        _addresses = addresses;
        _network = network;
        _messenger = messenger;
        _oEmbed = oEmbed;
    }

    /// <summary>The embed check of the last opened video; completed when none is running.</summary>
    public Task PendingEmbedCheck { get; private set; } = Task.CompletedTask;

    /// <summary>Raised when the page must load an address in the web view.</summary>
    public event EventHandler<string>? LoadRequested;

    /// <summary>The last address asked to be loaded; the page applies it when its web view is ready after the request.</summary>
    public string? RequestedUrl { get; private set; }

    /// <summary>Query parameter: identifies the caller's request.</summary>
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Query parameter: the starting search text (REQ-YTS-01).</summary>
    public string? SearchText { get; set; }

    /// <summary>Query parameter: comma-separated video ids already linked or pending (REQ-YTS-04).</summary>
    public string? AddedIdsRaw
    {
        set
        {
            _addedVideoIds.Clear();
            _addedVideoIds.UnionWith((value ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }
    }

    /// <summary>The bar is offered only while a video is open (REQ-YTS-03).</summary>
    public bool IsBarVisible => !IsLoadFailed && Status != YouTubeAddressStatus.NoVideo;

    public string AddButtonText => Status == YouTubeAddressStatus.AlreadyAdded ? AddedText : AddText;

    private bool CanAdd => !IsLoadFailed && Status == YouTubeAddressStatus.CanAdd;

    /// <summary>Loads the starting search. Later calls do nothing, so reappearing keeps the user's place.</summary>
    public void Start()
    {
        if (_started)
            return;

        _started = true;
        Load();
    }

    /// <summary>Called for every address the web view shows; the same address twice changes nothing.</summary>
    public void OnAddressChanged(string? address)
    {
        // Retry returns to the last web page, never to a blank or blocked address.
        if (Uri.TryCreate(address, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            _address = address;
        }

        var evaluation = _addresses.Evaluate(address, _addedVideoIds);
        var isOtherVideo = _videoId != evaluation.VideoId;
        _videoId = evaluation.VideoId;
        Status = evaluation.Status;

        if (!isOtherVideo)
            return;

        IsEmbedRefused = false;
        if (_videoId is { } videoId)
            PendingEmbedCheck = CheckEmbedAsync(videoId);
    }

    // Only a refusal is applied, and only while that video is still open.
    private async Task CheckEmbedAsync(string videoId)
    {
        if (!await Task.Run(() => _oEmbed.IsRefusedAsync(videoId)))
            return;

        RunOnUiThread(() =>
        {
            if (_videoId == videoId)
                IsEmbedRefused = true;
        });
    }

    /// <summary>The main page could not be loaded (REQ-YTS-09).</summary>
    public void OnLoadFailed() => IsLoadFailed = true;

    /// <summary>True for links that would leave the web view for another app (REQ-YTS-08).</summary>
    public bool IsBlockedLink(string? url) => YouTubeSearchLinkRules.IsLeavingAppLink(url);

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private void Add()
    {
        // Execute does not check CanExecute, so guard against a second tap on the same video.
        if (!CanAdd || _videoId is not { } videoId)
            return;

        _addedVideoIds.Add(videoId);
        Status = YouTubeAddressStatus.AlreadyAdded;
        _messenger.Send(new YouTubeVideoPickedMessage(RequestId, videoId));
    }

    [RelayCommand]
    private void Retry() => Load();

    private void Load()
    {
        if (!_network.HasInternetAccess)
        {
            IsLoadFailed = true;
            return;
        }

        IsLoadFailed = false;
        RequestedUrl = _address ?? YouTubeSearchLinkRules.BuildResultsUrlForText(SearchText);
        LoadRequested?.Invoke(this, RequestedUrl);
    }
}
