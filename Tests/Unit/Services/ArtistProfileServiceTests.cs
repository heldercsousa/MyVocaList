using MyVocaList.Contracts.DTOs;
using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Tests.Infrastructure;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.Rules;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Domain.Constants;
using MyVocaList.Domain.Exceptions;
using MyVocaList.Domain.UnitOfWork;

namespace MyVocaList.Tests.Unit.Services;

/// <summary>ArtistProfileService: MusicBrainz -> Wikidata -> Commons chain (REQ-MSRC-08, -09, -10; REQ-WIKI-02). Fake handler; no network.</summary>
public class ArtistProfileServiceTests
{
    private const string Mbid = "b10bbbfc-cf9e-42e0-be17-e2c3e1d2600d";

    private sealed class StubHandler(Func<Uri, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request.RequestUri!));
    }

    private static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private readonly Mock<IArtistRepository> _artists = new();
    private readonly Mock<IImageStore> _images = new();

    private readonly Mock<IWikidataArtistSearch> _search = new();

    private ArtistProfileService Create(Func<Uri, HttpResponseMessage> respond, IUnitOfWork? uow = null) =>
        new(new HttpClient(new StubHandler(respond)), new MusicBrainzRateLimiter(), _artists.Object,
            uow ?? PassthroughUnitOfWork.Over(_artists), _images.Object, NullLogger<ArtistProfileService>.Instance, _search.Object);

    private const string MbWithWikidata = """
        {"relations":[{"type":"wikidata","url":{"resource":"https://www.wikidata.org/wiki/Q1299"}}]}
        """;
    private const string MbNoWikidata = """
        {"relations":[{"type":"official homepage","url":{"resource":"https://example.org"}}]}
        """;
    private const string WdFull = """
        {"entities":{"Q1299":{"claims":{"P18":[{"mainsnak":{"datavalue":{"value":"The Beatles.jpg"}}}]},
         "descriptions":{"pt":{"value":"banda inglesa"},"en":{"value":"English band"}}}}}
        """;
    private const string WdNoP18 = """
        {"entities":{"Q1299":{"claims":{},"descriptions":{"en":{"value":"English band"}}}}}
        """;
    private const string CommonsFull = """
        {"query":{"pages":{"1":{"imageinfo":[{"thumburl":"https://upload.wikimedia.org/thumb/500px-x.jpg","url":"https://upload.wikimedia.org/x.jpg",
         "extmetadata":{"Artist":{"value":"<a href=\"//x\">Jane Doe</a>"},"LicenseShortName":{"value":"CC BY-SA 4.0"},"LicenseUrl":{"value":"https://creativecommons.org/licenses/by-sa/4.0"}}}]}}}}
        """;
    private const string CommonsNoLicense = """
        {"query":{"pages":{"1":{"imageinfo":[{"thumburl":"https://upload.wikimedia.org/thumb/500px-x.jpg","url":"https://upload.wikimedia.org/x.jpg",
         "extmetadata":{"Artist":{"value":"Jane Doe"}}}]}}}}
        """;

    private static Func<Uri, HttpResponseMessage> Chain(string mb, string wd, string commons) => uri =>
        uri.Host switch
        {
            "musicbrainz.org" => Json(mb),
            "www.wikidata.org" => Json(wd),
            "commons.wikimedia.org" => Json(commons),
            _ => Json("{}", HttpStatusCode.NotFound),
        };

    [Fact]
    public async Task GetAsync_FullChain_ReturnsUrlCreditDescription()
    {
        // [AC] REQ-WIKI-02: no releases are requested or returned; the Wikidata description stays
        var requests = new List<Uri>();
        var chain = Chain(MbWithWikidata, WdFull, CommonsFull);
        var sut = Create(uri => { requests.Add(uri); return chain(uri); });

        var profile = await sut.GetAsync(Mbid);

        Assert.NotNull(profile);
        Assert.Equal("https://upload.wikimedia.org/thumb/500px-x.jpg", profile.ImageUrl);
        Assert.Equal("Jane Doe, CC BY-SA 4.0", profile.ImageCredit);
        Assert.Equal("https://creativecommons.org/licenses/by-sa/4.0", profile.ImageLicenseUrl);
        Assert.Equal("banda inglesa", profile.Description);
        Assert.NotEmpty(requests);
        Assert.DoesNotContain(requests, u => u.Query.Contains("release-group"));
    }

    [Fact]
    public async Task GetAsync_NoWikidataRelation_ReturnsNullImage()
    {
        // [AC] REQ-MSRC-08: no free image -> placeholder
        var sut = Create(Chain(MbNoWikidata, WdFull, CommonsFull));

        var profile = await sut.GetAsync(Mbid);

        Assert.NotNull(profile);
        Assert.Null(profile.ImageUrl);
        Assert.Null(profile.ImageCredit);
        Assert.Null(profile.Description);
    }

    [Fact]
    public async Task GetAsync_NoP18_ReturnsNullImage()
    {
        // [AC] REQ-MSRC-08: Wikidata without P18 -> placeholder; description still returned (REQ-MSRC-09)
        var sut = Create(Chain(MbWithWikidata, WdNoP18, CommonsFull));

        var profile = await sut.GetAsync(Mbid);

        Assert.NotNull(profile);
        Assert.Null(profile.ImageUrl);
        Assert.Equal("English band", profile.Description);
    }

    [Fact]
    public async Task GetAsync_MissingLicense_ReturnsNullImage()
    {
        // [AC] REQ-MSRC-08: image only when the Commons file carries a licence
        var sut = Create(Chain(MbWithWikidata, WdFull, CommonsNoLicense));

        var profile = await sut.GetAsync(Mbid);

        Assert.NotNull(profile);
        Assert.Null(profile.ImageUrl);
        Assert.Null(profile.ImageCredit);
    }

    [Fact]
    public async Task GetAsync_NetworkFailure_ReturnsNull()
    {
        // [AC] REQ-MSRC-10: network failure leaves local data usable (null, no throw)
        var sut = Create(_ => throw new HttpRequestException("offline"));

        Assert.Null(await sut.GetAsync(Mbid));
    }

    // ── Photo adoption (REQ-MSRC-15) ───────────────────────────────────────────

    private const string LocalRef = "local:artists/0123456789abcdef0123456789abcdef";
    private const string PhotoUrl = "https://upload.wikimedia.org/thumb/500px-x.jpg";
    private static readonly ArtistProfileDto ProfileWithPhoto = new(PhotoUrl, "Jane, CC BY", "https://cc", null, null);

    private static Func<Uri, HttpResponseMessage> PhotoServer() => uri =>
        uri.Host == "upload.wikimedia.org"
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2, 3]) }
            : Json("{}", HttpStatusCode.NotFound);

    private void ArtistHas(string? imageUrl) =>
        _artists.Setup(a => a.GetByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Artist { Id = 7, Name = "A", ImageUrl = imageUrl });

    [Fact]
    public async Task AdoptPhotoIfMissingAsync_ArtistHasNoPicture_StoresPhotoAsArtistPicture()
    {
        // [AC] REQ-MSRC-15: the licensed photo becomes the artist picture when the artist has none
        ArtistHas(null);
        _images.Setup(i => i.ImportAsync(It.IsAny<Stream>(), ImageOwnerKind.Artist, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "ok", LocalRef));
        var sut = Create(PhotoServer());

        var reference = await sut.AdoptPhotoIfMissingAsync(7, ProfileWithPhoto);

        Assert.Equal(LocalRef, reference);
        _artists.Verify(a => a.UpdateAsync(It.Is<Artist>(x => x.ImageUrl == LocalRef), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AdoptPhotoIfMissingAsync_ArtistHasPicture_NeverReplacesIt()
    {
        // [AC] REQ-MSRC-15: a picture the user chose is never replaced
        ArtistHas("img/user.jpg");
        var sut = Create(PhotoServer());

        var reference = await sut.AdoptPhotoIfMissingAsync(7, ProfileWithPhoto);

        Assert.Null(reference);
        _images.Verify(i => i.ImportAsync(It.IsAny<Stream>(), It.IsAny<ImageOwnerKind>(), It.IsAny<CancellationToken>()), Times.Never);
        _artists.Verify(a => a.UpdateAsync(It.IsAny<Artist>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AdoptPhotoIfMissingAsync_ProfileHasNoPhoto_DoesNothing()
    {
        // [AC] REQ-MSRC-15: no licensed photo, nothing to adopt
        ArtistHas(null);
        var sut = Create(PhotoServer());

        var reference = await sut.AdoptPhotoIfMissingAsync(7, new ArtistProfileDto(null, null, null, null, null));

        Assert.Null(reference);
        _artists.Verify(a => a.UpdateAsync(It.IsAny<Artist>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AdoptPhotoIfMissingAsync_DownloadFails_ReturnsNullAndStoresNothing()
    {
        // [AC] REQ-MSRC-15: offline or failure leaves the artist without a picture
        ArtistHas(null);
        var sut = Create(_ => Json("{}", HttpStatusCode.InternalServerError));

        var reference = await sut.AdoptPhotoIfMissingAsync(7, ProfileWithPhoto);

        Assert.Null(reference);
        _artists.Verify(a => a.UpdateAsync(It.IsAny<Artist>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── Wikidata profile, lookup and preview (REQ-WIKI-06 to 10, 13) ───────────

    private const string Qid = "Q1299";
    private const string LicenseLink = "https://creativecommons.org/licenses/by-sa/4.0";
    private const string Credit = "Jane Doe, CC BY-SA 4.0";
    private readonly List<Uri> _requests = [];

    private Func<Uri, HttpResponseMessage> Server(string commons = CommonsFull, Action? onDownload = null, HttpStatusCode download = HttpStatusCode.OK) => uri =>
    {
        _requests.Add(uri);
        if (uri.Host == "upload.wikimedia.org")
        {
            onDownload?.Invoke();
            return new HttpResponseMessage(download) { Content = new ByteArrayContent([1, 2, 3]) };
        }
        return uri.Host == "www.wikidata.org" ? Json(WdFull) : Json(commons);
    };

    private void SearchFinds(string name) =>
        _search.Setup(s => s.SearchMusicActsAsync(name, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new WikidataArtist(Qid, name, "English band", null)]);

    private Artist Stored(string? imageUrl = null, string? wikidataId = null, bool declined = false)
    {
        var artist = new Artist
        {
            Id = 7, Name = "A", ImageUrl = imageUrl, PhotoDeclined = declined,
            ExternalId = wikidataId, ExternalProvider = wikidataId is null ? null : ProviderNames.Wikidata,
        };
        _artists.Setup(a => a.GetByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(artist);
        return artist;
    }

    private void IdBelongsTo(int artistId) =>
        _artists.Setup(a => a.GetByExternalIdAsync(Qid, ProviderNames.Wikidata, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Artist { Id = artistId, Name = "Other" });

    private void ImportReturns(bool success) =>
        _images.Setup(i => i.ImportAsync(It.IsAny<Stream>(), ImageOwnerKind.Artist, It.IsAny<CancellationToken>()))
            .ReturnsAsync((success, success ? "ok" : "bad image", success ? LocalRef : null));

    private void VerifyNothingWritten() =>
        _artists.Verify(a => a.UpdateAsync(It.IsAny<Artist>(), It.IsAny<CancellationToken>()), Times.Never);

    [Fact]
    public async Task GetProfile_StoredId_NoSearch()
    {
        // [AC] REQ-WIKI-06: the photo is the Commons picture of the artist's Wikidata entry
        var profile = await Create(Server()).GetProfileAsync(Qid, "A");

        Assert.Equal(new ArtistProfileDto(PhotoUrl, Credit, LicenseLink, "banda inglesa", Qid), profile);
        _search.Verify(s => s.SearchMusicActsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetProfile_NoId_UsesAutomaticMatch()
    {
        // [AC] REQ-WIKI-09: without a stored ID the automatic match is used
        SearchFinds("A");

        var profile = await Create(Server()).GetProfileAsync(null, "A");

        Assert.Equal(Qid, profile!.WikidataId);
        Assert.Equal(PhotoUrl, profile.ImageUrl);
    }

    [Fact]
    public async Task GetProfile_NoMatch_ReturnsEmptyProfile()
    {
        // [AC] REQ-WIKI-06: no Wikidata entry, no photo
        _search.Setup(s => s.SearchMusicActsAsync("A", It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var profile = await Create(Server()).GetProfileAsync(null, "A");

        Assert.Equal(new ArtistProfileDto(null, null, null, null, null), profile);
    }

    [Fact]
    public async Task GetProfile_NoLicence_NoPhoto()
    {
        // [AC] REQ-WIKI-06: no licence information, no photo
        var profile = await Create(Server(CommonsNoLicense)).GetProfileAsync(Qid, "A");

        Assert.Null(profile!.ImageUrl);
        Assert.Null(profile.ImageCredit);
    }

    [Fact]
    public async Task LookupAndAdopt_Found_StoresPictureCreditLinkAndId()
    {
        // [AC] REQ-WIKI-08: the found photo becomes the picture, with author, licence and licence link
        var artist = Stored();
        SearchFinds("A");
        ImportReturns(true);

        var result = await Create(Server()).LookupAndAdoptAsync(7);

        Assert.Equal((true, "", LocalRef), result);
        Assert.Equal((LocalRef, Credit, LicenseLink), (artist.ImageUrl, artist.PhotoCredit, artist.PhotoLicenseUrl));
        Assert.Equal((Qid, ProviderNames.Wikidata), (artist.ExternalId, artist.ExternalProvider));
        _artists.Verify(a => a.UpdateAsync(artist, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LookupAndAdopt_IdUsedByOtherArtist_NoIdNoPhoto()
    {
        // [AC] REQ-WIKI-09: an ID another artist uses is not stored and gives no photo
        var artist = Stored();
        SearchFinds("A");
        ImportReturns(true);
        IdBelongsTo(8);

        var result = await Create(Server()).LookupAndAdoptAsync(7);

        Assert.Equal((true, "", (string?)null), result);
        Assert.Null(artist.ExternalId);
        Assert.Null(artist.ImageUrl);
        VerifyNothingWritten();
    }

    [Fact]
    public async Task LookupAndAdopt_HasPicture_NoRequest()
    {
        // [AC] REQ-WIKI-07: only an artist with no picture is looked up
        Stored(imageUrl: "local:artists/user");

        var result = await Create(Server()).LookupAndAdoptAsync(7);

        Assert.Equal((true, "", (string?)null), result);
        Assert.Empty(_requests);
        _search.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task LookupAndAdopt_Declined_NoRequest()
    {
        // [AC] REQ-WIKI-10: a removed automatic photo is not fetched again
        Stored(declined: true);

        var result = await Create(Server()).LookupAndAdoptAsync(7);

        Assert.Equal((true, "", (string?)null), result);
        Assert.Empty(_requests);
        _search.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task LookupAndAdopt_UploadedDuringDownload_KeepsUpload()
    {
        // [AC] REQ-WIKI-08: a picture the user uploaded is never replaced
        var artist = Stored(wikidataId: Qid);
        ImportReturns(true);

        var result = await Create(Server(onDownload: () => artist.ImageUrl = "local:artists/user")).LookupAndAdoptAsync(7);

        Assert.Equal((true, "", (string?)null), result);
        Assert.Equal("local:artists/user", artist.ImageUrl);
        Assert.Null(artist.PhotoCredit);
    }

    [Fact]
    public async Task LookupAndAdopt_RenamedDuringDownload_WritesNothing()
    {
        // [AC] REQ-WIKI-09: a match by name is not stored once the name changed
        var artist = Stored();
        SearchFinds("A");
        ImportReturns(true);

        var result = await Create(Server(onDownload: () => artist.Name = "B")).LookupAndAdoptAsync(7);

        Assert.Equal((true, "", (string?)null), result);
        VerifyNothingWritten();
    }

    [Fact]
    public async Task LookupAndAdopt_NetworkFails_ReturnsFalse()
    {
        // [AC] REQ-WIKI-07: a failed lookup is reported, never thrown
        Stored(wikidataId: Qid);

        var result = await Create(_ => throw new HttpRequestException("offline")).LookupAndAdoptAsync(7);

        Assert.False(result.success);
        Assert.NotEmpty(result.message);
        Assert.Null(result.imageReference);
        VerifyNothingWritten();
    }

    [Fact]
    public async Task LookupAndAdopt_DownloadFails_ReturnsFalseAndStoresId()
    {
        // [AC] REQ-WIKI-09: the automatic match ID is stored even when the download fails
        var artist = Stored();
        SearchFinds("A");

        var result = await Create(Server(download: HttpStatusCode.InternalServerError)).LookupAndAdoptAsync(7);

        Assert.False(result.success);
        Assert.Null(result.imageReference);
        Assert.Equal(Qid, artist.ExternalId);
        Assert.Null(artist.ImageUrl);
        _artists.Verify(a => a.UpdateAsync(artist, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LookupAndAdopt_ImportFails_ReturnsFalse()
    {
        // [AC] REQ-WIKI-07: a photo that cannot be imported is a reported failure
        var artist = Stored(wikidataId: Qid);
        ImportReturns(false);

        var result = await Create(Server()).LookupAndAdoptAsync(7);

        Assert.False(result.success);
        Assert.Null(result.imageReference);
        Assert.Null(artist.ImageUrl);
    }

    [Fact]
    public async Task LookupAndAdopt_BadJson_ReturnsFalse()
    {
        // [AC] REQ-WIKI-07: a bad answer is reported, never thrown
        Stored(wikidataId: Qid);

        var result = await Create(_ => Json("<html>")).LookupAndAdoptAsync(7);

        Assert.False(result.success);
    }

    [Fact]
    public async Task LookupAndAdopt_ConstraintViolation_ReturnsFalse()
    {
        // [AC] REQ-WIKI-07: a rejected write is reported, never thrown
        Stored(wikidataId: Qid);
        ImportReturns(true);
        _artists.Setup(a => a.UpdateAsync(It.IsAny<Artist>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConstraintViolationException("duplicate", new InvalidOperationException()));

        var result = await Create(Server()).LookupAndAdoptAsync(7);

        Assert.False(result.success);
        Assert.Null(result.imageReference);
    }

    private sealed class TrackingUnitOfWork(IUnitOfWork inner) : IUnitOfWork
    {
        public bool Inside { get; private set; }
        public int Scopes { get; private set; }

        private async Task<T> Track<T>(Func<Task<T>> run)
        {
            Inside = true;
            Scopes++;
            try { return await run(); }
            finally { Inside = false; }
        }

        public Task<TResult> ExecuteAsync<TResult>(Func<IServiceProvider, Task<TResult>> body, CancellationToken ct = default) =>
            Track(() => inner.ExecuteAsync(body, ct));

        public Task ExecuteAsync(Func<IServiceProvider, Task> body, CancellationToken ct = default) =>
            Track(async () => { await inner.ExecuteAsync(body, ct); return true; });

        public Task<TResult> ExecuteReadAsync<TResult>(Func<IServiceProvider, Task<TResult>> body, CancellationToken ct = default) =>
            Track(() => inner.ExecuteReadAsync(body, ct));

        public Task FlushAsync(CancellationToken ct = default) => inner.FlushAsync(ct);
    }

    [Fact]
    public async Task LookupAndAdopt_NoHttpInsideUnitOfWork()
    {
        // [AC] REQ-WIKI-07: Save is never held up by the lookup; no HTTP or import inside a unit of work
        var uow = new TrackingUnitOfWork(PassthroughUnitOfWork.Over(_artists));
        Stored();
        var insideDuringWork = new List<bool>();
        _search.Setup(s => s.SearchMusicActsAsync("A", It.IsAny<CancellationToken>()))
            .Callback(() => insideDuringWork.Add(uow.Inside))
            .ReturnsAsync([new WikidataArtist(Qid, "A", "English band", null)]);
        _images.Setup(i => i.ImportAsync(It.IsAny<Stream>(), ImageOwnerKind.Artist, It.IsAny<CancellationToken>()))
            .Callback(() => insideDuringWork.Add(uow.Inside))
            .ReturnsAsync((true, "ok", LocalRef));
        var server = Server();
        var sut = Create(uri => { insideDuringWork.Add(uow.Inside); return server(uri); }, uow);

        await sut.LookupAndAdoptAsync(7);

        Assert.Equal(5, insideDuringWork.Count);   // search, entity, imageinfo, download, import
        Assert.DoesNotContain(true, insideDuringWork);
        Assert.Equal(2, uow.Scopes);
    }

    [Fact]
    public async Task GetProfileForArtist_AutomaticMatch_StoresId()
    {
        // [AC] REQ-WIKI-09: an ID found by the automatic match is stored on the artist, without a photo
        var artist = Stored();
        SearchFinds("A");

        var profile = await Create(Server()).GetProfileForArtistAsync(7);

        Assert.Equal("banda inglesa", profile!.Description);
        Assert.Equal((Qid, ProviderNames.Wikidata), (artist.ExternalId, artist.ExternalProvider));
        Assert.Null(artist.ImageUrl);
        _artists.Verify(a => a.UpdateAsync(artist, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetProfileForArtist_IdUsedByOther_StoresNothing()
    {
        // [AC] REQ-WIKI-09: an ID another artist uses is not stored; the description still shows
        var artist = Stored();
        SearchFinds("A");
        IdBelongsTo(8);

        var profile = await Create(Server()).GetProfileForArtistAsync(7);

        Assert.Equal("banda inglesa", profile!.Description);
        Assert.Null(artist.ExternalId);
        VerifyNothingWritten();
    }

    [Fact]
    public async Task Preview_LocalPicture_NoRequest()
    {
        // [AC] REQ-WIKI-13: the artist's own picture is previewed, with its credit
        var artist = Stored(imageUrl: LocalRef);
        artist.PhotoCredit = Credit;
        artist.PhotoLicenseUrl = LicenseLink;

        var preview = await Create(Server()).PreviewAsync(7, "A", null);

        Assert.Equal(new ArtistPictureDto(LocalRef, Credit, LicenseLink), preview);
        Assert.Empty(_requests);
    }

    [Fact]
    public async Task Preview_Declined_Null()
    {
        // [AC] REQ-WIKI-10: a removed automatic photo is not previewed either
        Stored(declined: true);

        Assert.Null(await Create(Server()).PreviewAsync(7, "A", null));
        Assert.Empty(_requests);
    }

    [Fact]
    public async Task Preview_WritesNothing()
    {
        // [AC] REQ-WIKI-13: the preview only displays
        SearchFinds("A");
        var uow = new TrackingUnitOfWork(PassthroughUnitOfWork.Over(_artists));

        var preview = await Create(Server(), uow).PreviewAsync(null, "A", null);

        Assert.Equal(new ArtistPictureDto(PhotoUrl, Credit, LicenseLink), preview);
        VerifyNothingWritten();
        _images.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Preview_IdOwnedByOther_Null()
    {
        // [AC] REQ-WIKI-09: no photo for an ID another artist uses
        Stored();
        SearchFinds("A");
        IdBelongsTo(8);

        Assert.Null(await Create(Server()).PreviewAsync(7, "A", null));
    }

    [Theory]
    [InlineData(typeof(HttpRequestException))]
    [InlineData(typeof(System.Text.Json.JsonException))]
    [InlineData(typeof(IOException))]
    [InlineData(typeof(TaskCanceledException))]
    public async Task Preview_HttpJsonOrIoError_Null(Type error)
    {
        // [AC] REQ-WIKI-13: a failed preview shows nothing
        var sut = Create(_ => throw (Exception)Activator.CreateInstance(error)!);

        Assert.Null(await sut.PreviewAsync(null, "A", Qid));
        Assert.Null(await sut.GetProfileAsync(Qid, "A"));
    }

    [Fact]
    public async Task LookupAndAdopt_CallerCancels_Throws()
    {
        // [AC] REQ-WIKI-07: caller cancellation is not reported as a lookup failure
        Stored(wikidataId: Qid);
        using var cts = new CancellationTokenSource();
        var sut = Create(_ => { cts.Cancel(); throw new TaskCanceledException(); });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sut.LookupAndAdoptAsync(7, cts.Token));
    }
}
