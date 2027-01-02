using Moq.Protected;
using System.Net;
using System.Text.Json;

namespace MyVocaList.Tests.Unit.Services;

public class VersionCheckServiceTests
{
    private readonly Mock<IHttpClientFactory> _factoryMock = new();
    private readonly Mock<ILogger<VersionCheckService>> _loggerMock = new();

    private static readonly string ValidManifestJson = JsonSerializer.Serialize(new
    {
        latestVersion = "2.0.0",
        minRequiredVersion = "1.5.0",
        storeUrls = new { android = "https://play.google.com/store/apps/details?id=com.myvocalist", ios = "https://apps.apple.com/app/id123" },
        updateMessage = "Please update to continue."
    });

    private void SetupHttpResponse(string json, HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
            });
        _factoryMock.Setup(f => f.CreateClient("version-check"))
            .Returns(new HttpClient(handler.Object));
    }

    private void SetupNetworkFailure()
    {
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Network unavailable"));
        _factoryMock.Setup(f => f.CreateClient("version-check"))
            .Returns(new HttpClient(handler.Object));
    }

    private VersionCheckService CreateSut(string currentVersion, string platformKey)
        => new(_factoryMock.Object, currentVersion, platformKey, _loggerMock.Object);

    // [AC] AC-UC-03: up to date proceeds; [AC] AC-UC-01: soft nudge above minimum; [AC] AC-UC-02: hard block below minimum;
    // [AC] AC-UC-06: SemVer pre-release 0.3.0-alpha.5 is older than 0.3.0
    [Theory]
    [InlineData("2.0.0", "2.0.0", "1.5.0", true, false, false)]
    [InlineData("1.8.0", "2.0.0", "1.5.0", false, true, false)]
    [InlineData("1.0.0", "2.0.0", "1.5.0", false, false, true)]
    [InlineData("0.3.0-alpha.5", "0.3.0", "0.1.0", false, true, false)]
    public async Task CheckForUpdatesAsync_Versions_ReturnsExpectedState(
        string currentVersion, string latestVersion, string minRequiredVersion,
        bool isUpToDate, bool isUpdateAvailable, bool isUpdateRequired)
    {
        var manifest = JsonSerializer.Serialize(new
        {
            latestVersion,
            minRequiredVersion,
            storeUrls = new { android = "https://play.google.com/store/apps/details?id=com.myvocalist", ios = "https://apps.apple.com/app/id123" },
            updateMessage = "Please update to continue."
        });
        SetupHttpResponse(manifest);
        var sut = CreateSut(currentVersion, "android");

        var result = await sut.CheckForUpdatesAsync();

        Assert.Equal(isUpToDate, result.IsUpToDate);
        Assert.Equal(isUpdateAvailable, result.IsUpdateAvailable);
        Assert.Equal(isUpdateRequired, result.IsUpdateRequired);

        if (isUpToDate)
            return;

        Assert.Equal(latestVersion, result.LatestVersion);
        Assert.Contains("play.google.com", result.StoreUrl);
        Assert.Equal("Please update to continue.", result.UpdateMessage);
    }

    // [AC] AC-UC-05: iOS URL returned for iOS platform; validation rule: missing storeUrls key -> empty string, no crash
    [Theory]
    [InlineData(true, "https://apps.apple.com/app/id123")]
    [InlineData(false, "")]
    public async Task CheckForUpdatesAsync_StoreUrlForIos_IsIosUrlOrEmptyWhenMissing(bool includeIosUrl, string expectedStoreUrl)
    {
        var storeUrls = includeIosUrl
            ? (object)new { android = "https://play.google.com", ios = "https://apps.apple.com/app/id123" }
            : new { android = "https://play.google.com" };
        var manifest = JsonSerializer.Serialize(new
        {
            latestVersion = "2.0.0",
            minRequiredVersion = "1.5.0",
            storeUrls,
            updateMessage = ""
        });
        SetupHttpResponse(manifest);
        var sut = CreateSut("1.8.0", "ios");

        var result = await sut.CheckForUpdatesAsync();

        Assert.True(result.IsUpdateAvailable);
        Assert.Equal(expectedStoreUrl, result.StoreUrl);
    }

    // [AC] AC-UC-04: fail-open on network error; validation rule: malformed JSON -> fail-open
    [Theory]
    [InlineData("NetworkFailure")]
    [InlineData("MalformedJson")]
    public async Task CheckForUpdatesAsync_Unreadable_FailsOpenToUpToDate(string failure)
    {
        if (failure == "NetworkFailure")
        {
            SetupNetworkFailure();
        }
        else
        {
            SetupHttpResponse("{ not valid json {{");
        }
        var sut = CreateSut("1.0.0", "android");

        var result = await sut.CheckForUpdatesAsync();

        Assert.True(result.IsUpToDate);
        Assert.False(result.IsUpdateRequired);
    }
}
