using CommunityToolkit.Maui;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Serilog;
using Syncfusion.Maui.Core.Hosting;
using Syncfusion.Maui.Toolkit.Hosting;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.UnitOfWork;
using MyVocaList.Extensions;
using MyVocaList.Infra;
using MyVocaList.Infra.Interceptor;
using MyVocaList.Infra.Repository;
using CommunityToolkit.Mvvm.Messaging;
#if DEBUG
using MauiDevFlow.Agent;
#endif

namespace MyVocaList;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        // Load appsettings.json from embedded resource (optional — missing file or empty DSN is fine)
        var assembly = typeof(MauiProgram).Assembly;
        IConfiguration config = new ConfigurationBuilder().Build(); // empty fallback
        var resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("appsettings.json", StringComparison.OrdinalIgnoreCase));
        if (resourceName != null)
        {
            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream != null)
                config = new ConfigurationBuilder().AddJsonStream(stream).Build();
        }

        // REQ-UIMIG-16: the key is generated at build time from SYNCFUSION_LICENSE_KEY; empty (Debug without a key) shows the trial notice.
        if (!string.IsNullOrEmpty(SyncfusionLicense.Key))
            Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense(SyncfusionLicense.Key);

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .ConfigureSyncfusionCore()
            .ConfigureSyncfusionToolkit()
            .ConfigureFonts(fonts =>
            {
                // Roboto for Material Design 3
                fonts.AddFont("Roboto-Regular.ttf", "RobotoRegular");
                fonts.AddFont("Roboto-Medium.ttf", "RobotoMedium");
                fonts.AddFont("Roboto-Bold.ttf", "RobotoBold");
            });

#if DEBUG
        builder.AddMauiDevFlowAgent();
        // REQ-DLH-01..04: debug builds keep the loading shimmer on screen; release builds have no hold (zero default).
        MyVocaList.UI.Services.LoadingHold.Duration = TimeSpan.FromMilliseconds(1500);
#endif

        // Database
        var dbPath = Path.Combine(FileSystem.AppDataDirectory, "MyVocaList.db");
        var backupDir = Path.Combine(FileSystem.AppDataDirectory, "backups");
        var logDir = Path.Combine(FileSystem.AppDataDirectory, "logs");

        builder.Services.AddSingleton<CollationInterceptor>();
        builder.Services.AddSingleton<ITransactionLogWriter>(_ => new TransactionLogWriter(logDir));
        builder.Services.AddSingleton<TransactionLogInterceptor>();
        // AddDbContextFactory(..., ServiceLifetime.Scoped) registers BOTH IDbContextFactory<AppDbContext>
        // and AppDbContext itself as scoped services (EF Core 6.0+ behaviour) — repository constructors
        // that inject AppDbContext directly keep working unchanged. IUnitOfWork owns the short-lived
        // scope per write (REQ-UOW-01). Interceptors + NoTracking are preserved verbatim (REQ-UOW-14).
        builder.Services.AddDbContextFactory<AppDbContext>((sp, options) =>
        {
            options.UseSqlite($"Data Source={dbPath}")
                   .AddInterceptors(
                       sp.GetRequiredService<CollationInterceptor>(),
                       sp.GetRequiredService<TransactionLogInterceptor>())
                   .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
        }, ServiceLifetime.Scoped);
        // IUnitOfWork itself is registered by AddAppServices() below — single registration site,
        // shared by production and the DI-composition test harness.

        // Backup & Restore
        builder.Services.AddScoped<IBackupRepository, BackupRepository>();
        builder.Services.AddScoped<IBackupService>(sp => new BackupService(
            sp.GetRequiredService<IBackupRepository>(),
            sp.GetRequiredService<IUnitOfWork>(),
            sp.GetRequiredService<ITransactionLogWriter>(),
            sp.GetRequiredService<ILogger<BackupService>>(),
            dbPath,
            backupDir));
        builder.Services.AddTransient<BackupRestoreViewModel>();

        // Repositories, HTTP metadata providers, and business services
        // (extracted to a testable extension — see BUG-021 DI regression tests)
        builder.Services.AddAppServices(config);

        // MAUI-platform services
        builder.Services.AddSingleton<IPreferences>(_ => Preferences.Default);
        builder.Services.AddSingleton<IAppInfo>(_ => AppInfo.Current);
        builder.Services.AddSingleton<IFileSystem>(_ => FileSystem.Current);
        builder.Services.AddSingleton<IWhatsNewService, WhatsNewService>();

        // Version check — reads platform info at registration time (Singleton)
        builder.Services.AddHttpClient("version-check");
        builder.Services.AddSingleton<IVersionCheckService>(sp => new VersionCheckService(
            sp.GetRequiredService<IHttpClientFactory>(),
            AppInfo.Current.VersionString,
            DeviceInfo.Current.Platform == DevicePlatform.iOS ? "ios" : "android",
            sp.GetRequiredService<ILogger<VersionCheckService>>()));
        builder.Services.AddSingleton<ISnackbarComponent, SnackbarComponent>();
        builder.Services.AddSingleton<MyVocaList.Domain.ServicesInterfaces.ISharedLinkInbox, MyVocaList.UI.Services.SharedLinkInbox>(); // REQ-MSRC-06
        builder.Services.AddSingleton<ISecureStorageWrapper, SecureStorageWrapper>();
        builder.Services.AddSingleton<INavigationService, MyVocaList.UI.Services.NavigationService>();
        // REQ-SFT-53: device network state for the offline check. Kept here (not in AddAppServices) so the
        // off-device DI test graph never resolves Connectivity.Current (design.md § 3.6).
        builder.Services.AddSingleton<IConnectivity>(_ => Connectivity.Current);
        builder.Services.AddSingleton<INetworkStatus, MyVocaList.UI.Services.MauiNetworkStatus>();
        builder.Services.AddSingleton<MyVocaList.UI.Services.IMapPickerPreferences, MyVocaList.UI.Services.MauiMapPickerPreferences>();
        // REQ-PIC-05..11: picture upload. Kept here (not in AddAppServices) because ImageStoreOptions reads
        // FileSystem.AppDataDirectory and IImageProcessor / IPhotoPicker are platform-bound, so the
        // off-device DI test graph never resolves them. IImageMaintenanceService lives here too: it needs IImageStore.
        builder.Services.AddSingleton(_ => new ImageStoreOptions(MyVocaList.UI.Services.AppImagePaths.ImagesRoot));
        builder.Services.AddSingleton<IImageProcessor, MyVocaList.UI.Services.PlatformImageProcessor>();
        builder.Services.AddSingleton<IImageStore, ImageStore>();
        builder.Services.AddSingleton<MyVocaList.UI.Services.IPhotoPicker, MyVocaList.UI.Services.MauiPhotoPicker>();
        builder.Services.AddScoped<IImageMaintenanceService, ImageMaintenanceService>();
        builder.Services.AddSingleton<IMessenger>(WeakReferenceMessenger.Default);
        builder.Services.AddHttpClient();
#if ANDROID
        builder.Services.AddSingleton<IOverlayService, MyVocaList.Platforms.Android.Services.OverlayService>();
#else
        builder.Services.AddSingleton<IOverlayService, NoOpOverlayService>();
#endif

        // Shell
        builder.Services.AddSingleton<AppShellViewModel>();
        builder.Services.AddSingleton<AppShell>();

        // ViewModels
        builder.Services.AddTransient<VenuesViewModel>();
        builder.Services.AddTransient<QueueViewModel>();
        builder.Services.AddTransient<QueueLiveViewModel>();
        builder.Services.AddTransient<QueuePerformanceViewModel>();
        builder.Services.AddTransient<EventFormViewModel>();
        builder.Services.AddTransient<AddSingerSheetViewModel>();
        builder.Services.AddTransient<SongPickerSheetViewModel>();
        builder.Services.AddTransient<VenueFormViewModel>();
        builder.Services.AddTransient<PersonsViewModel>();
        builder.Services.AddTransient<PersonFormViewModel>();
        builder.Services.AddTransient<ArtistsViewModel>();
        builder.Services.AddTransient<ArtistFormViewModel>();
        builder.Services.AddTransient<SongsViewModel>();
        builder.Services.AddTransient<SongFormViewModel>();
        builder.Services.AddTransient<VenueMapPickerViewModel>();
        builder.Services.AddTransient<YouTubePlayerViewModel>();
        builder.Services.AddTransient<YouTubeSearchViewModel>();

        // Pages
        builder.Services.AddTransient<VenueMapPickerPage>();
        builder.Services.AddTransient<YouTubePlayerPage>();
        builder.Services.AddTransient<YouTubeSearchPage>();
        builder.Services.AddTransient<VenuesPage>();
        builder.Services.AddTransient<MyVocaList.UI.Pages.Queue.QueuePage>();
        builder.Services.AddTransient<MyVocaList.UI.Pages.Queue.EventFormPage>();
        builder.Services.AddTransient<MyVocaList.UI.Pages.Queue.QueueLivePage>();
        builder.Services.AddTransient<MyVocaList.UI.Pages.Queue.QueuePerformancePage>();
        builder.Services.AddTransient<PeoplePage>();
        builder.Services.AddTransient<SongsPage>();
        builder.Services.AddTransient<ArtistsPage>();
        builder.Services.AddTransient<FeedbackPage>();
        builder.Services.AddTransient<VenueFormPage>();
        builder.Services.AddTransient<PersonFormPage>();
        builder.Services.AddTransient<ArtistFormPage>();
        builder.Services.AddTransient<SongFormPage>();
        builder.Services.AddTransient<BackupRestorePage>();
        builder.Services.AddTransient<SettingsViewModel>();
        builder.Services.AddTransient<SettingsPage>();
        builder.Services.AddTransient<AboutViewModel>();
        builder.Services.AddTransient<AboutPage>();

        // Feedback
        builder.Services.AddTransient<IFeedbackService, FeedbackService>();
        builder.Services.AddTransient<FeedbackViewModel>();
        builder.Services.AddHttpClient("feedback");
        builder.Services.AddSingleton<IDeviceInfo>(DeviceInfo.Current);
        // IAppInfo is registered once, above with the other MAUI-platform services (REQ-UOW-21).

        // Register Serilog (file + debug sinks always; Sentry sink in release builds when DSN is set)
        // Assign Log.Logger so GlobalExceptionHandler's static Log.Fatal/Error calls are captured.
        var serilogLogger = LoggingConfiguration.Build(config);
        Log.Logger = serilogLogger;
        builder.Logging.AddSerilog(serilogLogger, dispose: true);

#if !DEBUG
        var sentryDsn = config["Sentry:Dsn"];
        if (!string.IsNullOrWhiteSpace(sentryDsn))
        {
            builder.UseSentry(options =>
            {
                options.Dsn = sentryDsn;
                options.Release = AppInfo.VersionString;
                options.Environment = "production";
                options.AttachScreenshot = false;
            });
        }
#endif
        return builder.Build();
    }

}
