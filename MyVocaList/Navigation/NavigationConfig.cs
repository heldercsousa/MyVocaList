using MyVocaList.UI.Pages.Queue;

namespace MyVocaList.Navigation;

/// <summary>
/// Defines the app's navigation structure: page type map and flyout menu groups.
/// </summary>
public static class NavigationConfig
{
    public static readonly Dictionary<string, Type> PageTypes = new()
    {
        [Routes.QueuePage] = typeof(QueuePage),
        [Routes.Venues] = typeof(VenuesPage),
        [Routes.People] = typeof(PeoplePage),
        [Routes.Artists] = typeof(ArtistsPage),
        [Routes.Songs] = typeof(SongsPage),
        [Routes.Preferences] = typeof(SettingsPage),
        [Routes.Backup] = typeof(BackupRestorePage),
        [Routes.About] = typeof(AboutPage),
    };

    public static List<MenuGroup> BuildMenuGroups(ICommand navigateCommand) =>
    [
        new MenuGroup("Management", [
            new MenuItemDescription("Queue",          "queue_music_outlined",          Routes.QueuePage,   navigateCommand),
            new MenuItemDescription("Venues",        "nightlife_outlined",            Routes.Venues,      navigateCommand),
            new MenuItemDescription("Singers",        "group_outlined",                Routes.People,      navigateCommand),
        ]),
        new MenuGroup("Catalog", [
            new MenuItemDescription("Artists", "group_outlined",      Routes.Artists, navigateCommand),
            new MenuItemDescription("Songs",   "music_note_outlined", Routes.Songs,   navigateCommand),
        ]),
        new MenuGroup("System", [
            new MenuItemDescription("Preferences",    "settings_outlined",             Routes.Preferences, navigateCommand),
            new MenuItemDescription("Backup & Restore","cloud_sync_outlined",          Routes.Backup,      navigateCommand),
            new MenuItemDescription("About",          "info_outlined",                 Routes.About,       navigateCommand),
            new MenuItemDescription("Exit",           "logout_outlined",               Routes.Exit,        navigateCommand)
        ])
    ];

    public const string AppDescription = "Karaoke Queue Manager";
}
