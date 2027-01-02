using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using MyVocaList.Contracts.DTOs.Venues;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Services.Places;

namespace MyVocaList.Tests.Unit.Services.Places;

/// <summary>
/// V11 — <see cref="VenuePictureLookupService"/> resolution order, request shape, offline and failure handling
/// (REQ-VEN-38, 39). Uses a fake <see cref="HttpMessageHandler"/>; no network.
/// </summary>
public class VenuePictureLookupServiceTests
{
    private const string WikidataClaimsPrefix = "/w/api.php?action=wbgetclaims&entity=";

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<Uri> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Requests.Add(request.RequestUri!);
            return Task.FromResult(respond(request));
        }
    }

    private static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static INetworkStatus Online() => Mock.Of<INetworkStatus>(network => network.HasInternetAccess == true);

    private static INetworkStatus Offline() => Mock.Of<INetworkStatus>(network => network.HasInternetAccess == false);

    private static (VenuePictureLookupService Service, StubHandler Handler) Create(
        Func<HttpRequestMessage, HttpResponseMessage> respond,
        INetworkStatus? network = null)
    {
        var handler = new StubHandler(respond);
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://www.wikidata.org/") };
        return (new VenuePictureLookupService(client, network ?? Online(), NullLogger<VenuePictureLookupService>.Instance), handler);
    }

    private static string ClaimsWith(string property, string fileName) =>
        "{\"claims\":{\"" + property + "\":[{\"mainsnak\":{\"datavalue\":{\"value\":\"" + fileName + "\",\"type\":\"string\"}}}]}}";

    private const string EmptyClaims = "{\"claims\":{}}";

    [Fact]
    public async Task ResolveAsync_LogoStatementP154_ReturnsEscapedCommonsFilePathAtWidth512()
    {
        // [AC] REQ-VEN-38: the Wikidata logo statement P154 gives the Commons file address with width 512; spaces become underscores and the name is escaped
        var (service, handler) = Create(_ => Json(ClaimsWith("P154", "São Paulo Bar.png")));

        var uri = await service.ResolveAsync(new VenuePictureSource("Q918151", null, null));

        Assert.Equal("https://commons.wikimedia.org/wiki/Special:FilePath/S%C3%A3o_Paulo_Bar.png?width=512", uri?.AbsoluteUri);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task ResolveAsync_WikidataRequest_UsesClaimsApiWithEntityId()
    {
        // [AC] REQ-VEN-38: the Wikidata request is w/api.php?action=wbgetclaims&entity=<id>&format=json
        var (service, handler) = Create(_ => Json(EmptyClaims));

        await service.ResolveAsync(new VenuePictureSource("Q918151", null, null));

        var uri = Assert.Single(handler.Requests);
        Assert.Equal(WikidataClaimsPrefix + "Q918151&format=json", uri.PathAndQuery);
    }

    [Fact]
    public async Task ResolveAsync_NoP154_FallsBackToImageStatementP18()
    {
        // [AC] REQ-VEN-38: without a logo statement, the image statement P18 is used
        var (service, _) = Create(_ => Json(ClaimsWith("P18", "Bar photo.jpg")));

        var uri = await service.ResolveAsync(new VenuePictureSource("Q918151", null, null));

        Assert.Equal("https://commons.wikimedia.org/wiki/Special:FilePath/Bar_photo.jpg?width=512", uri?.AbsoluteUri);
    }

    [Fact]
    public async Task ResolveAsync_NoClaimsForWikidataId_FallsToCommonsFileWithoutSecondRequest()
    {
        // [AC] REQ-VEN-38: when the Wikidata answer has no picture, the Commons file name is used
        var (service, handler) = Create(_ => Json(EmptyClaims));

        var uri = await service.ResolveAsync(new VenuePictureSource("Q918151", "Bar.png", null));

        Assert.Equal("https://commons.wikimedia.org/wiki/Special:FilePath/Bar.png?width=512", uri?.AbsoluteUri);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task ResolveAsync_NoClaimsAndNoCommonsFile_FallsToImageAddress()
    {
        // [AC] REQ-VEN-38: when neither Wikidata nor Commons gives a picture, the image address is used
        var (service, _) = Create(_ => Json(EmptyClaims));

        var uri = await service.ResolveAsync(new VenuePictureSource("Q918151", null, "https://example.org/bar.jpg"));

        Assert.Equal("https://example.org/bar.jpg", uri?.AbsoluteUri);
    }

    public static TheoryData<string?, string?, string> LocalSourceCases => new()
    {
        // a Commons file name is resolved to its Special:FilePath address without a request
        { "Bar Logo.png", null, "https://commons.wikimedia.org/wiki/Special:FilePath/Bar_Logo.png?width=512" },
        // an image address is returned as the picture address without a request
        { null, "https://example.org/bar.jpg", "https://example.org/bar.jpg" },
    };

    // [AC] REQ-VEN-38: a Commons file name or an image address is resolved locally, without any request
    [Theory]
    [MemberData(nameof(LocalSourceCases))]
    public async Task ResolveAsync_LocalSource_ReturnsPictureAddressWithoutRequest(string? commonsFile, string? imageUrl, string expected)
    {
        var (service, handler) = Create(_ => Json(EmptyClaims));

        var uri = await service.ResolveAsync(new VenuePictureSource(null, commonsFile, imageUrl));

        Assert.Equal(expected, uri?.AbsoluteUri);
        Assert.Empty(handler.Requests);
    }

    // [AC] REQ-VEN-38: given an empty picture source, no picture request is sent
    // [AC] REQ-VEN-39: with no internet access the picture is skipped without a request
    [Theory]
    [InlineData(null, false)]
    [InlineData("Q918151", true)]
    public async Task ResolveAsync_NoPictureRequestSent_ReturnsNull(string? entityId, bool offline)
    {
        var (service, handler) = Create(_ => Json(ClaimsWith("P154", "Bar.png")), offline ? Offline() : Online());

        var uri = await service.ResolveAsync(new VenuePictureSource(entityId, null, null));

        Assert.Null(uri);
        Assert.Empty(handler.Requests);
    }

    public static TheoryData<string> FailedWikidataAnswers => new() { "timeout", "http-error", "malformed-json" };

    // [AC] REQ-VEN-39: a timeout, an HTTP error or a malformed answer from Wikidata gives no picture and no error
    [Theory]
    [MemberData(nameof(FailedWikidataAnswers))]
    public async Task ResolveAsync_FailedWikidataAnswer_ReturnsNullWithoutThrowing(string failure)
    {
        var (service, _) = Create(_ => failure switch
        {
            "timeout" => throw new TaskCanceledException("timeout"),
            "http-error" => Json("{}", HttpStatusCode.InternalServerError),
            _ => Json("{not json"),
        });

        var uri = await service.ResolveAsync(new VenuePictureSource("Q918151", null, null));

        Assert.Null(uri);
    }
}
