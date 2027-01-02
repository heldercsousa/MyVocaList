using System.Linq;
using System.Net.Http;
using System.Reflection;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.EntityFrameworkCore;
using MyVocaList.Extensions;
using MyVocaList.Infra;
using MyVocaList.Services.Places;
using MyVocaList.UI.Services;

namespace MyVocaList.Tests.Unit.DependencyInjection;

/// <summary>
/// DI-resolution regression tests for BUG-021 (SongsPage FAB crash):
/// "Unable to resolve service for type 'MyVocaList.Domain.ServicesInterfaces.ISimilarityScorer'
/// while attempting to activate 'MyVocaList.Services.ArtistResolutionService'."
/// Verifies the app's real registration graph (via ServiceCollectionExtensions.AddAppServices)
/// can activate every service in the SongFormViewModel dependency chain.
/// </summary>
public class AppServicesRegistrationTests
{
    private static ServiceProvider BuildProvider(Action<IServiceCollection>? extra = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        // Repositories need an AppDbContext registration; it is never queried here.
        services.AddDbContext<AppDbContext>(o => o.UseSqlite("Data Source=:memory:"));
        services.AddAppServices();
        extra?.Invoke(services);
        return services.BuildServiceProvider();
    }

    /// <summary>MAUI-platform-only dependencies, registered in MauiProgram.cs, mocked here. INetworkStatus is registered in MauiProgram.cs, not AddAppServices (D21).</summary>
    private static void AddMauiPlatformMocks(IServiceCollection services)
    {
        services.AddSingleton(Mock.Of<ISnackbarComponent>());
        services.AddSingleton(Mock.Of<ISecureStorageWrapper>());
        services.AddSingleton(Mock.Of<ISharedLinkInbox>()); // registered in MauiProgram.cs (REQ-MSRC-06)
        services.AddSingleton<IMessenger>(new WeakReferenceMessenger());
        services.AddSingleton(Mock.Of<INavigationService>());
        services.AddSingleton(Mock.Of<INetworkStatus>());
        // IImageStore and IPhotoPicker are registered in MauiProgram.cs (platform paths, MediaPicker).
        services.AddSingleton(Mock.Of<IImageStore>());
        services.AddSingleton(Mock.Of<IPhotoPicker>());
    }

    [Fact]
    // [BUG] BUG-021: FAB on SongsPage crashes (ISimilarityScorer not registered in DI); the artist, song, suggestion and lyrics services and the full SongFormViewModel graph must all resolve
    // [AC] REQ-SFT-02: the title search service resolves from AddAppServices
    // [AC] REQ-LYR-15: ISongLyricsService resolves
    public void AddAppServices_Resolves()
    {
        using var provider = BuildProvider(services =>
        {
            AddMauiPlatformMocks(services);
            services.AddTransient<SongFormViewModel>();
        });
        using var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;

        Assert.NotNull(sp.GetRequiredService<IArtistResolutionService>());
        Assert.NotNull(sp.GetRequiredService<ISongResolutionService>());
        Assert.NotNull(sp.GetRequiredService<ISongSuggestionService>());
        Assert.NotNull(sp.GetRequiredService<ISongLyricsService>());
        Assert.NotNull(sp.GetRequiredService<SongFormViewModel>());
    }

    [Fact]
    // [AC] BUG-082: providers resolve with their configured typed HttpClient
    // [AC] REQ-VEN-34: the Nominatim client has its base address and app User-Agent
    // [AC] REQ-VEN-40: the picture resolver's client has the Wikidata base address and the app User-Agent
    // [AC] REQ-LYR-15: the LRCLIB client resolves with its base address and identified User-Agent
    public void AddAppServices_HttpClientsConfigured()
    {
        using var provider = BuildProvider(services =>
        {
            // INetworkStatus is registered in MauiProgram.cs, not AddAppServices (D21).
            services.AddSingleton(Mock.Of<INetworkStatus>());
        });
        using var scope = provider.CreateScope();

        var metadataProviders = scope.ServiceProvider.GetServices<IMusicMetadataProvider>().ToList();
        Assert.NotEmpty(metadataProviders);
        foreach (var metadataProvider in metadataProviders)
        {
            var httpClient = ReadHttpClient(metadataProvider);
            Assert.NotNull(httpClient.BaseAddress);
            Assert.Contains("MyVocaList", httpClient.DefaultRequestHeaders.UserAgent.ToString());
        }

        var geocoding = scope.ServiceProvider.GetRequiredService<IGeocodingProvider>();
        Assert.IsType<NominatimGeocodingProvider>(geocoding);
        var nominatimClient = ReadHttpClient(geocoding);
        Assert.Equal(new Uri("https://nominatim.openstreetmap.org/"), nominatimClient.BaseAddress);
        Assert.Contains("MyVocaList/1.0", nominatimClient.DefaultRequestHeaders.UserAgent.ToString());

        var venueResolver = scope.ServiceProvider.GetRequiredService<IVenuePictureLookupService>();
        var venueClient = ReadHttpClient(venueResolver);
        Assert.Equal(new Uri("https://www.wikidata.org/"), venueClient.BaseAddress);
        Assert.Contains("MyVocaList/1.0", venueClient.DefaultRequestHeaders.UserAgent.ToString());

        var lyricsProvider = scope.ServiceProvider.GetRequiredService<ILyricsProvider>();
        var lyricsClient = Assert.IsType<HttpClient>(
            typeof(LrclibLyricsProvider)
                .GetField("_httpClient", BindingFlags.NonPublic | BindingFlags.Instance)!
                .GetValue(lyricsProvider));
        Assert.Equal(new Uri("https://lrclib.net/"), lyricsClient.BaseAddress);
        Assert.Contains("MyVocaList/1.0", lyricsClient.DefaultRequestHeaders.UserAgent.ToString());
    }

    [Fact]
    // [AC] REQ-VEN-34: IPlaceLookupService resolves; the gate is one instance across scopes
    public void AddAppServices_PlaceLookup_ResolvesWithSingletonGate()
    {
        using var provider = BuildProvider(services =>
        {
            // INetworkStatus is registered in MauiProgram.cs, not AddAppServices (D21).
            services.AddSingleton(Mock.Of<INetworkStatus>());
        });

        using var firstScope = provider.CreateScope();
        var lookup = firstScope.ServiceProvider.GetRequiredService<IPlaceLookupService>();
        var firstGate = firstScope.ServiceProvider.GetRequiredService<PlaceLookupGate>();
        using var secondScope = provider.CreateScope();
        var secondGate = secondScope.ServiceProvider.GetRequiredService<PlaceLookupGate>();

        Assert.NotNull(lookup);
        Assert.Same(firstGate, secondGate);
    }

    private static HttpClient ReadHttpClient(object instance)
    {
        var field = instance.GetType().GetField("_httpClient", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(field);
        return (HttpClient)field!.GetValue(instance)!;
    }
}
