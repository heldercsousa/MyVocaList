using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.UnitOfWork;
using MyVocaList.Infra.Repository;
using MyVocaList.Services.Places;

namespace MyVocaList.Extensions;

/// <summary>
/// Registers the platform-independent application services (repositories, HTTP metadata
/// providers, and business services). Extracted from <c>MauiProgram.CreateMauiApp</c> so the
/// registration graph can be verified by DI-resolution regression tests (BUG-021).
/// MAUI-platform-only registrations (DbContext paths, secure storage, pages, ViewModels,
/// Shell) remain in <c>MauiProgram.cs</c>.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Adds repositories, music metadata HTTP providers, and business services.</summary>
    /// <param name="services">The service collection to register into.</param>
    /// <param name="configuration">Local config; supplies <c>UserAgent:Contact</c> for Wikimedia requests (optional).</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddAppServices(this IServiceCollection services, IConfiguration? configuration = null)
    {
        // Unit of Work — owns the short-lived AppDbContext per write (REQ-UOW-01). Registered here
        // (not in MauiProgram.cs) so every composition built from AddAppServices — production and
        // test harness alike — can activate the services that depend on it.
        services.AddSingleton<IUnitOfWork, MyVocaList.Infra.UnitOfWork.UnitOfWork>();

        // Repositories
        services.AddScoped<IVenueRepository, VenueRepository>();
        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<IQueueEntryRepository, QueueEntryRepository>();
        services.AddScoped<IPersonRepository, PersonRepository>();
        services.AddScoped<IArtistRepository, ArtistRepository>();
        services.AddScoped<ISongRepository, SongRepository>();
        services.AddScoped<ICatalogRepository, CatalogRepository>();

        // HTTP Clients — music metadata providers
        // The User-Agent contact comes only from local config ("UserAgent:Contact", never committed); a missing
        // value logs ONE warning.
        var contact = configuration?["UserAgent:Contact"];
        var missingContactWarned = 0;

        // iTunes Search API (REQ-ITS-01, -06): keyless song-title suggestions; one shared 20-calls-per-minute budget.
        services.AddSingleton<ITunesRequestBudget>();
        services.AddHttpClient<ITunesSearchProvider>(client =>
        {
            client.BaseAddress = new Uri("https://itunes.apple.com/");
            var version = typeof(ITunesSearchProvider).Assembly.GetName().Version?.ToString(2) ?? "1.0";
            client.DefaultRequestHeaders.UserAgent.ParseAdd($"MyVocaList/{version}");
        });
        // Resolve via the typed-client factory (sp.GetRequiredService<TProvider>()) instead of
        // AddScoped<IMusicMetadataProvider, TProvider>() — the latter constructs a second,
        // independent instance through ActivatorUtilities, bypassing the typed HttpClient pipeline
        // above and injecting an unconfigured HttpClient (no BaseAddress/User-Agent) (BUG-082).
        services.AddScoped<IMusicMetadataProvider>(sp => sp.GetRequiredService<ITunesSearchProvider>());

        // Artist profile (REQ-WIKI-06..10): Wikidata + Commons; typed client (BUG-082).
        services.AddHttpClient<ArtistProfileService>(client =>
        {
            var version = typeof(ArtistProfileService).Assembly.GetName().Version?.ToString(2) ?? "1.0";
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgentBuilder.Build(version, contact));
            client.Timeout = TimeSpan.FromMilliseconds(MyVocaList.Domain.Constants.SearchConstants.PlaceLookupTimeoutMilliseconds);
        });
        services.AddScoped<IArtistProfileService>(sp => sp.GetRequiredService<ArtistProfileService>());
        // REQ-WIKI-07: background photo lookup; opens its own scope per lookup, so Save never waits.
        services.AddSingleton<IArtistPhotoLookupQueue, ArtistPhotoLookupQueue>();

        // Wikidata artist name search (REQ-WIKI-04). Typed client, same rule as above (BUG-082).
        services.AddHttpClient<WikidataArtistSearch>((sp, client) =>
        {
            var version = typeof(WikidataArtistSearch).Assembly.GetName().Version?.ToString(2) ?? "1.0";
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgentBuilder.Build(version, contact));
            client.Timeout = TimeSpan.FromMilliseconds(MyVocaList.Domain.Constants.SearchConstants.PlaceLookupTimeoutMilliseconds);
            if (string.IsNullOrWhiteSpace(contact) && Interlocked.Exchange(ref missingContactWarned, 1) == 0)
                sp.GetRequiredService<ILoggerFactory>().CreateLogger<WikidataArtistSearch>()
                    .LogWarning("UserAgent:Contact is not configured; Wikidata requests are sent without a contact in the User-Agent.");
        });
        services.AddScoped<IWikidataArtistSearch>(sp => sp.GetRequiredService<WikidataArtistSearch>());

        // Place lookup (venue map picker, REQ-VEN-25..28, 34). Same typed-client rule as above (BUG-082):
        // the provider is resolved through its typed HttpClient, never AddScoped<IGeocodingProvider, NominatimGeocodingProvider>().
        services.AddHttpClient<NominatimGeocodingProvider>(client =>
        {
            client.BaseAddress = new Uri("https://nominatim.openstreetmap.org/");
            client.DefaultRequestHeaders.UserAgent.ParseAdd("MyVocaList/1.0 (https://github.com/heldercsousa/myvocalist)");
        });
        services.AddScoped<IGeocodingProvider>(sp => sp.GetRequiredService<NominatimGeocodingProvider>());
        // One gate for every scope: the usage rules (1 request per second, 100 remembered answers) are app-wide.
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<PlaceLookupGate>();
        services.AddScoped<IPlaceLookupService, PlaceLookupService>();

        // Venue picture from a map pick (REQ-VEN-38..40). Same typed-client rule as the Nominatim client above (BUG-082).
        services.AddHttpClient<VenuePictureLookupService>(client =>
        {
            client.BaseAddress = new Uri("https://www.wikidata.org/");
            client.DefaultRequestHeaders.UserAgent.ParseAdd("MyVocaList/1.0 (https://github.com/heldercsousa/myvocalist)");
            client.Timeout = TimeSpan.FromMilliseconds(MyVocaList.Domain.Constants.SearchConstants.PlaceLookupTimeoutMilliseconds);
        });
        services.AddScoped<IVenuePictureLookupService>(sp => sp.GetRequiredService<VenuePictureLookupService>());

        // Picture download for the venue form (REQ-VEN-38, 39). Typed client, same rule as above; absolute addresses only.
        services.AddHttpClient<RemoteImageFetcher>(client =>
        {
            client.DefaultRequestHeaders.UserAgent.ParseAdd("MyVocaList/1.0 (https://github.com/heldercsousa/myvocalist)");
            client.Timeout = TimeSpan.FromMilliseconds(MyVocaList.Domain.Constants.SearchConstants.PlaceLookupTimeoutMilliseconds);
        });
        services.AddScoped<IRemoteImageFetcher>(sp => sp.GetRequiredService<RemoteImageFetcher>());

        // Lyrics source (LRCLIB). Same typed-client pattern as above (BUG-082): the interface
        // resolves through the typed-client factory, never AddScoped<ILyricsProvider, LrclibLyricsProvider>().
        services.AddHttpClient<LrclibLyricsProvider>(client =>
        {
            client.BaseAddress = new Uri("https://lrclib.net/");
            client.DefaultRequestHeaders.UserAgent.ParseAdd("MyVocaList/1.0 (https://github.com/heldercsousa/myvocalist)");
        });
        services.AddScoped<ILyricsProvider>(sp => sp.GetRequiredService<LrclibLyricsProvider>());
        services.AddScoped<ISongLyricsService, SongLyricsService>();

        // REQ-MSRC-14: keyless YouTube oEmbed. Same typed-client pattern as above.
        services.AddHttpClient<YouTubeOEmbedClient>(client =>
        {
            client.BaseAddress = new Uri("https://www.youtube.com/");
            client.DefaultRequestHeaders.UserAgent.ParseAdd("MyVocaList/1.0 (https://github.com/heldercsousa/myvocalist)");
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        services.AddScoped<IYouTubeOEmbedClient>(sp => sp.GetRequiredService<YouTubeOEmbedClient>());

        // Services
        services.AddScoped<IVenueService, VenueService>();
        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IQueueService, QueueService>();
        services.AddScoped<IQueueEstimateService, QueueEstimateService>();
        // Singleton: resolves scoped repositories itself via IServiceScopeFactory (no captive dependency).
        services.AddSingleton<IQueueUndoService, QueueUndoService>();
        services.AddScoped<IPersonService, PersonService>();
        services.AddScoped<IArtistService, ArtistService>();
        services.AddScoped<ISongService, SongService>();
        services.AddScoped<ICatalogService, CatalogService>();
        // BUG-021 fix: ArtistResolutionService and SongResolutionService require ISimilarityScorer;
        // it was never registered, crashing SongFormPage activation at navigation time.
        services.AddScoped<ISimilarityScorer, Infra.Similarity.SimilarityScorer>();
        services.AddScoped<IArtistResolutionService, ArtistResolutionService>();
        services.AddScoped<ISongResolutionService, SongResolutionService>();
        services.AddScoped<ISongSuggestionService, SongSuggestionService>();
        services.AddScoped<IArtistSuggestionService, ArtistSuggestionService>();
        services.AddScoped<ISharedVideoService, SharedVideoService>(); // REQ-MSRC-11, -12

        // YouTube Karaoke
        services.AddScoped<ISongKaraokeUrlRepository, SongKaraokeUrlRepository>();
        services.AddScoped<ISongKaraokeUrlService, SongKaraokeUrlService>();
        services.AddScoped<INextSingerAlertService, NextSingerAlertService>();
        services.AddScoped<IYouTubeAddressService, YouTubeAddressService>(); // REQ-YTS-04

        // REQ-QUEUE-43: platform wrapper over DeviceDisplay.KeepScreenOn.
        services.AddSingleton<IScreenAwakeService, ScreenAwakeService>();

        return services;
    }
}
