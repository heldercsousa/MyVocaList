using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyVocaList.Contracts.DTOs;
using MyVocaList.Domain.Constants;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.Rules;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Infra;
using MyVocaList.Services;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.UnitOfWork;

/// <summary>BUG-102: the automatic artist photo is never saved. Real UnitOfWork and real SQLite; a mocked unit of work hides it.</summary>
public class Bug102RegressionTests
{
    private const string LocalRef = "local:artists/0123456789abcdef0123456789abcdef";
    private const string Qid = "Q15862";

    private const string Entity = """
        {"entities":{"Q15862":{"claims":{"P18":[{"mainsnak":{"datavalue":{"value":"Queen.jpg"}}}]},"descriptions":{"en":{"value":"British rock band"}}}}}
        """;
    private const string EntityNoPhoto = """
        {"entities":{"Q15862":{"claims":{},"descriptions":{"en":{"value":"British rock band"}}}}}
        """;
    private const string Commons = """
        {"query":{"pages":{"1":{"imageinfo":[{"thumburl":"https://upload.wikimedia.org/x.jpg",
         "extmetadata":{"Artist":{"value":"Jane"},"LicenseShortName":{"value":"CC BY 4.0"},"LicenseUrl":{"value":"https://cc"}}}]}}}}
        """;

    private sealed class StubHandler(string entity, Action onDownload) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri!.Host == "upload.wikimedia.org")
            {
                onDownload();
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2, 3]) });
            }

            var body = request.RequestUri.Host == "www.wikidata.org" ? entity : Commons;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
        }
    }

    private static UnitOfWorkTestHost CreateHost(string entity, Action? onDownload = null)
    {
        var images = new Mock<IImageStore>();
        images.Setup(i => i.ImportAsync(It.IsAny<Stream>(), ImageOwnerKind.Artist, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "ok", LocalRef));
        var search = new Mock<IWikidataArtistSearch>();
        search.Setup(s => s.SearchMusicActsAsync("Queen", It.IsAny<CancellationToken>()))
            .ReturnsAsync([new WikidataArtist(Qid, "Queen", "British rock band", null)]);

        return UnitOfWorkTestHost.Create(services =>
        {
            services.AddHttpClient<ArtistProfileService>()
                .ConfigurePrimaryHttpMessageHandler(() => new StubHandler(entity, onDownload ?? (() => { })));
            services.AddSingleton(images.Object);
            services.AddSingleton(search.Object);
        });
    }

    private static async Task<int> SeedArtistAsync(UnitOfWorkTestHost host)
    {
        var artist = new Artist { Name = "Queen" };
        host.Db.Artists.Add(artist);
        await host.Db.SaveChangesAsync();
        return artist.Id;
    }

    private static Task<Artist?> ReadAsync(UnitOfWorkTestHost host, int id) =>
        host.Db.Artists.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id);

    [Fact]
    public async Task AdoptPhoto_RealUnitOfWork_PersistsPicture()
    {
        // [AC] REQ-WIKI-08: a found photo becomes the artist's picture
        await using var host = CreateHost(Entity);
        var id = await SeedArtistAsync(host);

        var result = await host.Resolve<IArtistProfileService>().LookupAndAdoptAsync(id);

        Assert.Equal((true, "", LocalRef), result);
        var stored = await ReadAsync(host, id);
        Assert.Equal(LocalRef, stored!.ImageUrl);
        Assert.Equal(("Jane, CC BY 4.0", "https://cc"), (stored.PhotoCredit, stored.PhotoLicenseUrl));
        Assert.Equal((Qid, ProviderNames.Wikidata), (stored.ExternalId, stored.ExternalProvider));
    }

    [Fact]
    public async Task LookupAndAdopt_NoPhoto_PersistsIdOnly()
    {
        // [AC] REQ-WIKI-09: an ID found by the automatic match is stored on the artist
        await using var host = CreateHost(EntityNoPhoto);
        var id = await SeedArtistAsync(host);

        var result = await host.Resolve<IArtistProfileService>().LookupAndAdoptAsync(id);

        Assert.Equal((true, "", (string?)null), result);
        var stored = await ReadAsync(host, id);
        Assert.Equal(Qid, stored!.ExternalId);
        Assert.Null(stored.ImageUrl);
    }

    [Fact]
    public async Task LookupAndAdopt_ArtistDeletedDuringDownload_WritesNothing()
    {
        // [AC] REQ-WIKI-07: a failure or a deleted artist never brings the row back
        UnitOfWorkTestHost? host = null;
        var id = 0;
        host = CreateHost(Entity, () =>
        {
            using var scope = host!.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<AppDbContext>().Artists.Where(a => a.Id == id).ExecuteDelete();
        });
        await using var _ = host;
        id = await SeedArtistAsync(host);

        var result = await host.Resolve<IArtistProfileService>().LookupAndAdoptAsync(id);

        Assert.Equal((true, "", (string?)null), result);
        Assert.Empty(await host.Db.Artists.AsNoTracking().ToListAsync());
    }
}
