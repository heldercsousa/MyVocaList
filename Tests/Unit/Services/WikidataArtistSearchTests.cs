using System.Net;
using System.Text;
using System.Text.Json;
using MyVocaList.Services;
using Xunit;

namespace MyVocaList.Tests.Unit.Services;

public class WikidataArtistSearchTests
{
    // Captured from the live API on 2026-12-10 (search=Slim Shady, language=en), trimmed to the fields read.
    private const string AliasResponse = """
        {"searchinfo":{"search":"Slim Shady"},"search":[
        {"id":"Q5608","label":"Eminem","description":"American rapper, record producer and actor",
         "match":{"type":"alias","language":"en","text":"Slim Shady"},"aliases":["Slim Shady"]},
        {"id":"Q10372380","label":"Slim Shady","description":"alter ego of the rapper Eminem",
         "match":{"type":"label","language":"en","text":"Slim Shady"}},
        {"id":"Q2524545","label":"The Slim Shady Show","description":"television series",
         "match":{"type":"alias","language":"en","text":"Slim Shady Show"},"aliases":["Slim Shady Show"]}
        ],"success":1}
        """;

    private const string NoMusicActResponse = """
        {"search":[{"id":"Q1","label":"Queen","description":"female monarch",
         "match":{"type":"label","language":"en","text":"Queen"}}],"success":1}
        """;

    private const string BandResponse = """
        {"search":[{"id":"Q15862","label":"Queen","description":"British rock band",
         "match":{"type":"label","language":"en","text":"Queen"}}],"success":1}
        """;

    private sealed class StubHandler(Func<string, string> respond, HttpStatusCode status = HttpStatusCode.OK)
        : HttpMessageHandler
    {
        public List<Uri> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(respond(request.RequestUri!.Query), Encoding.UTF8, "application/json"),
            });
        }
    }

    private static WikidataArtistSearch Create(StubHandler handler) => new(new HttpClient(handler));

    [Fact]
    public async Task Search_PtQueriedOnlyWhenEnHasNoMusicAct()
    {
        // [AC] REQ-WIKI-04: music acts come from Wikidata; pt is asked only when en has none, descriptions stay English

        // en has a music act: one request, no pt request
        var bandHandler = new StubHandler(_ => BandResponse);

        var bandResults = await Create(bandHandler).SearchMusicActsAsync("Queen & Co");

        Assert.Equal("Q15862", Assert.Single(bandResults).Id);
        Assert.Equal(
            "https://www.wikidata.org/w/api.php?action=wbsearchentities&type=item&format=json" +
            "&language=en&uselang=en&limit=10&search=Queen%20%26%20Co",
            Assert.Single(bandHandler.Requests).AbsoluteUri);

        // en has none: pt is asked next
        var fallbackHandler = new StubHandler(q => q.Contains("language=pt") ? BandResponse : NoMusicActResponse);

        var fallbackResults = await Create(fallbackHandler).SearchMusicActsAsync("Queen");

        Assert.Equal("Q15862", Assert.Single(fallbackResults).Id);
        Assert.Equal(2, fallbackHandler.Requests.Count);
        Assert.Contains("language=en&uselang=en", fallbackHandler.Requests[0].Query);
        Assert.Contains("language=pt&uselang=en", fallbackHandler.Requests[1].Query);
    }

    [Fact]
    public async Task Search_FiltersNonMusicActs_KeepsOrder()
    {
        // [AC] REQ-WIKI-04: only music acts are suggested, in Wikidata's order
        var handler = new StubHandler(_ => AliasResponse);

        var results = await Create(handler).SearchMusicActsAsync("Slim Shady");

        Assert.Equal(["Q5608", "Q10372380"], results.Select(r => r.Id));
        Assert.Equal("Eminem", results[0].Label);
        Assert.Equal("American rapper, record producer and actor", results[0].Description);
    }

    [Fact]
    public async Task Search_AliasMatch_SetsMatchedAlias()
    {
        // [AC] REQ-WIKI-09: the automatic match can use the alias Wikidata matched
        var handler = new StubHandler(_ => AliasResponse);

        var results = await Create(handler).SearchMusicActsAsync("Slim Shady");

        Assert.Equal("Slim Shady", results[0].MatchedAlias);
        Assert.Null(results[1].MatchedAlias);
    }

    [Fact]
    public async Task Search_HttpError_Throws()
    {
        // [AC] REQ-WIKI-04: a failed request is reported, not turned into an empty list
        var handler = new StubHandler(_ => string.Empty, HttpStatusCode.ServiceUnavailable);

        await Assert.ThrowsAsync<HttpRequestException>(() => Create(handler).SearchMusicActsAsync("Queen"));
    }

    [Fact]
    public async Task Search_ErrorBodyWithoutResults_Throws()
    {
        // [AC] REQ-WIKI-04: an API error body (HTTP 200) is reported, not turned into an empty list
        var handler = new StubHandler(_ => """{"error":{"code":"badvalue"}}""");

        await Assert.ThrowsAsync<JsonException>(() => Create(handler).SearchMusicActsAsync("Queen"));
    }
}
