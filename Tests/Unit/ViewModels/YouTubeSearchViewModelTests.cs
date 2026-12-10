using CommunityToolkit.Mvvm.Messaging;
using Moq;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Services;
using MyVocaList.UI.Messages;
using MyVocaList.UI.ViewModels;
using Xunit;

namespace MyVocaList.Tests.Unit.ViewModels;

public class YouTubeSearchViewModelTests
{
    private const string ResultsAddress = "https://m.youtube.com/results?search_query=karaoke";
    private const string VideoAddress = "https://m.youtube.com/watch?v=dQw4w9WgXcQ&pp=abc";
    private const string VideoId = "dQw4w9WgXcQ";
    private const string OtherAddress = "https://m.youtube.com/watch?v=9bZkp7q19f0";

    private readonly Mock<INetworkStatus> _network = new();
    private readonly Mock<IYouTubeOEmbedClient> _oEmbed = new();
    private readonly WeakReferenceMessenger _messenger = new();
    private readonly List<YouTubeVideoPickedMessage> _sent = [];
    private readonly List<string> _loads = [];

    public YouTubeSearchViewModelTests()
    {
        _network.SetupGet(n => n.HasInternetAccess).Returns(true);
        _messenger.Register<YouTubeVideoPickedMessage>(this, (_, m) => _sent.Add(m));
    }

    private YouTubeSearchViewModel CreateViewModel(string? added = null, string? searchText = null)
    {
        var vm = new YouTubeSearchViewModel(new YouTubeAddressService(), _network.Object, _messenger, _oEmbed.Object)
        {
            RequestId = "request-1",
            SearchText = searchText,
            AddedIdsRaw = added,
        };
        vm.LoadRequested += (_, url) => _loads.Add(url);
        return vm;
    }

    // [AC] REQ-YTS-02: the page opens YouTube's search with the starting search text.
    [Theory]
    [InlineData("My Way Sinatra karaoke", "My%20Way%20Sinatra%20karaoke")]
    [InlineData(null, "karaoke")]
    public void Start_Online_LoadsResultsForSearchText(string? searchText, string encoded)
    {
        var vm = CreateViewModel(searchText: searchText);

        vm.Start();
        vm.Start();

        Assert.Equal(["https://www.youtube.com/results?search_query=" + encoded], _loads);
        Assert.False(vm.IsLoadFailed);
    }

    // [AC] REQ-YTS-03: no bar while no video is open.
    [Fact]
    public void OnAddressChanged_NoVideo_HidesBar()
    {
        var vm = CreateViewModel();
        vm.OnAddressChanged(VideoAddress);

        vm.OnAddressChanged(ResultsAddress);

        Assert.False(vm.IsBarVisible);
        Assert.False(vm.AddCommand.CanExecute(null));
    }

    // [AC] REQ-YTS-03: with a video open the bar offers "Add to song"; nothing is sent without the tap.
    [Fact]
    public void OnAddressChanged_NewVideo_OffersAddWithoutSending()
    {
        var vm = CreateViewModel();

        vm.OnAddressChanged(VideoAddress);

        Assert.True(vm.IsBarVisible);
        Assert.Equal("Add to song", vm.AddButtonText);
        Assert.True(vm.AddCommand.CanExecute(null));
        Assert.Empty(_sent);
    }

    // [AC] REQ-YTS-04: a linked or pending video shows "Added".
    [Fact]
    public void OnAddressChanged_LinkedVideo_ShowsAdded()
    {
        var vm = CreateViewModel(added: "9bZkp7q19f0," + VideoId);

        vm.OnAddressChanged(VideoAddress);

        Assert.True(vm.IsBarVisible);
        Assert.Equal("Added", vm.AddButtonText);
        Assert.False(vm.AddCommand.CanExecute(null));
    }

    // [AC] REQ-YTS-06: adding sends the id once, marks it added and keeps the page ready for more videos.
    [Fact]
    public void Add_SendsOneMessagePerVideo_AndShowsAdded()
    {
        var vm = CreateViewModel();
        vm.OnAddressChanged(VideoAddress);

        vm.AddCommand.Execute(null);
        vm.AddCommand.Execute(null);

        Assert.Equal([new YouTubeVideoPickedMessage("request-1", VideoId)], _sent);
        Assert.Equal("Added", vm.AddButtonText);
        Assert.False(vm.AddCommand.CanExecute(null));

        vm.OnAddressChanged(OtherAddress);
        vm.AddCommand.Execute(null);
        vm.OnAddressChanged(VideoAddress);

        Assert.Equal(2, _sent.Count);
        Assert.Equal("Added", vm.AddButtonText);
    }

    // [AC] REQ-YTS-05: a refused video warns, and "Add to song" stays available.
    [Fact]
    public async Task OnAddressChanged_RefusedVideo_WarnsAndStillOffersAdd()
    {
        _oEmbed.Setup(c => c.IsRefusedAsync(VideoId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var vm = CreateViewModel();

        vm.OnAddressChanged(VideoAddress);
        await vm.PendingEmbedCheck;
        vm.OnAddressChanged(VideoAddress);

        Assert.True(vm.IsEmbedRefused);
        Assert.True(vm.AddCommand.CanExecute(null));
        _oEmbed.Verify(c => c.IsRefusedAsync(VideoId, It.IsAny<CancellationToken>()), Times.Once);
    }

    // [AC] REQ-YTS-05: leaving the refused video removes the warning.
    [Theory]
    [InlineData(OtherAddress)]
    [InlineData(ResultsAddress)]
    public async Task OnAddressChanged_LeavingRefusedVideo_ClearsWarning(string next)
    {
        _oEmbed.Setup(c => c.IsRefusedAsync(VideoId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var vm = CreateViewModel();
        vm.OnAddressChanged(VideoAddress);
        await vm.PendingEmbedCheck;

        vm.OnAddressChanged(next);
        await vm.PendingEmbedCheck;

        Assert.False(vm.IsEmbedRefused);
    }

    // [AC] REQ-YTS-05: a late answer for a previous video is ignored.
    [Fact]
    public async Task OnAddressChanged_LateAnswerForPreviousVideo_IsIgnored()
    {
        var answer = new TaskCompletionSource<bool>();
        _oEmbed.Setup(c => c.IsRefusedAsync(VideoId, It.IsAny<CancellationToken>())).Returns(answer.Task);
        var vm = CreateViewModel();
        vm.OnAddressChanged(VideoAddress);
        var firstCheck = vm.PendingEmbedCheck;

        vm.OnAddressChanged(OtherAddress);
        answer.SetResult(true);
        await firstCheck;

        Assert.False(vm.IsEmbedRefused);
    }

    // [AC] REQ-YTS-08: links that would leave for the YouTube app are blocked.
    [Theory]
    [InlineData("intent://watch?v=dQw4w9WgXcQ#Intent;scheme=vnd.youtube;end", true)]
    [InlineData("vnd.youtube:dQw4w9WgXcQ", true)]
    [InlineData("market://details?id=com.google.android.youtube", true)]
    [InlineData("https://m.youtube.com/watch?v=dQw4w9WgXcQ", false)]
    [InlineData("about:blank", false)]
    public void IsBlockedLink_BlocksAppLinksOnly(string url, bool blocked)
    {
        Assert.Equal(blocked, CreateViewModel().IsBlockedLink(url));
    }

    // [AC] REQ-YTS-09: offline shows the empty state; Retry loads once the connection is back.
    [Fact]
    public void Start_Offline_ShowsFailureUntilRetryOnline()
    {
        _network.SetupGet(n => n.HasInternetAccess).Returns(false);
        var vm = CreateViewModel();

        vm.Start();
        vm.RetryCommand.Execute(null);

        Assert.True(vm.IsLoadFailed);
        Assert.Empty(_loads);

        _network.SetupGet(n => n.HasInternetAccess).Returns(true);
        vm.RetryCommand.Execute(null);

        Assert.False(vm.IsLoadFailed);
        Assert.Single(_loads);
    }

    // [AC] REQ-YTS-09: a load failure shows the empty state without the bar; Retry reloads the last address.
    [Fact]
    public void OnLoadFailed_HidesBar_AndRetryReloadsLastAddress()
    {
        var vm = CreateViewModel();
        vm.Start();
        vm.OnAddressChanged(VideoAddress);

        vm.OnLoadFailed();

        Assert.True(vm.IsLoadFailed);
        Assert.False(vm.IsBarVisible);
        Assert.False(vm.AddCommand.CanExecute(null));

        vm.RetryCommand.Execute(null);

        Assert.False(vm.IsLoadFailed);
        Assert.Equal(VideoAddress, _loads[^1]);
        Assert.True(vm.IsBarVisible);
    }
}
