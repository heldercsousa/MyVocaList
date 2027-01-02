using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using MyVocaList.Contracts.DTOs.Venues;
using MyVocaList.Services.Places;

namespace MyVocaList.Tests.Unit.Services.Places;

/// <summary>
/// REQ-VEN-37 — the picture source a looked-up place carries: extra-tag request, extra-tag parsing (provider) and the
/// acceptance rules of the tags (mapper). Uses a fake <see cref="HttpMessageHandler"/>; no network.
/// </summary>
public class NominatimPictureSourceTests
{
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

    private static (NominatimGeocodingProvider Provider, StubHandler Handler) CreateProvider(string body)
    {
        var handler = new StubHandler(_ => Json(body));
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://nominatim.openstreetmap.org/") };
        return (new NominatimGeocodingProvider(client, NullLogger<NominatimGeocodingProvider>.Instance), handler);
    }

    private static VenuePictureSource MapTags(IReadOnlyDictionary<string, string>? tags)
    {
        var record = new GeocodingRecord(
            -23.5614,
            -46.6559,
            "Bar Brahma",
            "amenity",
            "Bar Brahma, São Paulo",
            new Dictionary<string, string>(),
            tags);
        var source = NominatimAddressMapper.ToPlace(record).PictureSource;
        Assert.NotNull(source);
        return source;
    }

    private static IReadOnlyDictionary<string, string> Tags(params (string Key, string Value)[] pairs) =>
        pairs.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

    [Fact]
    public async Task ReverseAsync_ExtratagsObject_ParsesStringValuesOnly()
    {
        // [AC] REQ-VEN-37: the extratags object is parsed; non-string values are ignored
        const string body =
            "{\"lat\":\"1.5\",\"lon\":\"2.5\",\"extratags\":{\"wikidata\":\"Q1\",\"image\":\"https://example.org/a.jpg\",\"capacity\":40}}";
        var (provider, _) = CreateProvider(body);

        var record = await provider.ReverseAsync(1.5, 2.5, "en-US");

        Assert.NotNull(record);
        Assert.Equal("Q1", record.ExtraTags!["wikidata"]);
        Assert.Equal("https://example.org/a.jpg", record.ExtraTags["image"]);
        Assert.False(record.ExtraTags.ContainsKey("capacity"));
    }

    public static TheoryData<(string Key, string Value)[], string> WikidataCases => new()
    {
        // given brand:wikidata = Q918151 and wikidata = Q1, the Wikidata id is Q918151
        { [("brand:wikidata", "Q918151"), ("wikidata", "Q1")], "Q918151" },
        // the wikidata tag is used when brand:wikidata is absent
        { [("wikidata", "Q1")], "Q1" },
    };

    // [AC] REQ-VEN-37: brand:wikidata wins over wikidata; the wikidata tag is used when brand:wikidata is absent
    [Theory]
    [MemberData(nameof(WikidataCases))]
    public void ToPlace_WikidataTags_BrandFirstThenWikidata((string Key, string Value)[] tags, string expected)
    {
        var source = MapTags(Tags(tags));

        Assert.Equal(expected, source.WikidataId);
    }

    [Theory]
    [InlineData("918151")]
    [InlineData("Q")]
    [InlineData("Qabc")]
    [InlineData("q1")]
    [InlineData("Q1 x")]
    [InlineData("https://www.wikidata.org/wiki/Q1")]
    public void ToPlace_InvalidWikidataId_IsRejected(string invalid)
    {
        // [AC] REQ-VEN-37: a Wikidata id is accepted only when it matches Q followed by digits
        var source = MapTags(Tags(("wikidata", invalid)));

        Assert.Null(source.WikidataId);
    }

    [Theory]
    [InlineData("File:Bar Logo.png", "Bar Logo.png")]
    [InlineData("Category:Bars", null)]
    [InlineData("Bar Logo.png", null)]
    [InlineData("File:   ", null)]
    public void ToPlace_CommonsValue_OnlyFilePrefixedValueIsKept(string value, string? expected)
    {
        // [AC] REQ-VEN-37: a wikimedia_commons value is accepted only when it starts with File:, and the prefix is dropped
        var source = MapTags(Tags(("wikimedia_commons", value)));

        Assert.Equal(expected, source.CommonsFile);
    }

    [Theory]
    [InlineData("https://example.org/bar.jpg", "https://example.org/bar.jpg")]
    [InlineData("http://example.org/bar.jpg", null)]
    [InlineData("ftp://example.org/bar.jpg", null)]
    [InlineData("/bar.jpg", null)]
    [InlineData("not a url", null)]
    public void ToPlace_ImageTag_OnlyAbsoluteHttpsAddressIsKept(string value, string? expected)
    {
        // [AC] REQ-VEN-37: an image tag is accepted only when it is an absolute https address
        var source = MapTags(Tags(("image", value)));

        Assert.Equal(expected, source.ImageUrl);
    }
}
