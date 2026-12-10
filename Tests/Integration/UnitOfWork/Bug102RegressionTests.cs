using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyVocaList.Contracts.DTOs;
using MyVocaList.Domain.Entity;
using MyVocaList.Domain.Rules;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Services;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Integration.UnitOfWork;

/// <summary>BUG-102: the automatic artist photo is never saved. Real UnitOfWork and real SQLite; a mocked unit of work hides it.</summary>
public class Bug102RegressionTests
{
    private const string LocalRef = "local:artists/0123456789abcdef0123456789abcdef";

    private sealed class StubHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2, 3]) });
    }

    [Fact]
    public async Task AdoptPhoto_RealUnitOfWork_PersistsPicture()
    {
        // [AC] REQ-WIKI-08: a found photo becomes the artist's picture
        var images = new Mock<IImageStore>();
        images.Setup(i => i.ImportAsync(It.IsAny<Stream>(), ImageOwnerKind.Artist, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "ok", LocalRef));
        await using var host = UnitOfWorkTestHost.Create(services =>
        {
            services.AddHttpClient<ArtistProfileService>().ConfigurePrimaryHttpMessageHandler(() => new StubHandler());
            services.AddSingleton(images.Object);
        });
        var artist = new Artist { Name = "Queen" };
        host.Db.Artists.Add(artist);
        await host.Db.SaveChangesAsync();
        var sut = host.Resolve<IArtistProfileService>();

        var reference = await sut.AdoptPhotoIfMissingAsync(
            artist.Id, new ArtistProfileDto("https://upload.wikimedia.org/x.jpg", "Jane, CC BY", "https://cc", null));

        Assert.Equal(LocalRef, reference);
        var stored = await host.Db.Artists.AsNoTracking().SingleAsync(a => a.Id == artist.Id);
        Assert.Equal(LocalRef, stored.ImageUrl);
    }
}
