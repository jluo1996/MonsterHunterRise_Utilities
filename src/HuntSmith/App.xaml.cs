using HuntSmith.Core.Catalog;
using HuntSmith.Core.Mods.Deployment;
using HuntSmith.Core.Operations;
using HuntSmith.Services;
using HuntSmith.ViewModels;
using HuntSmith.Views;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using System.Windows;

namespace HuntSmith
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private AppLog? log;
#if DEBUG
        private const bool PreviewUpdates = true;
#else
        private const bool PreviewUpdates = false;
#endif

        public ThemeManager Theme { get; } = new(new ThemeSettingsStore(ThemeSettingsStore.DefaultPath));

        private readonly System.Net.Http.HttpClient updateHttp = new();

        public UpdateViewModel Updates { get; }

        public App()
        {
            ThemeSettingsStore settings = new(ThemeSettingsStore.DefaultPath);
            Updates = new UpdateViewModel(
                new Core.Updates.GitHubReleaseClient(updateHttp, PreviewUpdates),
                new Core.Updates.UpdateDownloader(updateHttp, System.IO.Path.Combine(System.IO.Path.GetTempPath(), "HuntSmithUpdate")),
                new MsiexecLauncher(),
                settings.LoadUpdates, settings.SaveUpdates,
                AppVersionProvider.GetVersion(), Shutdown);
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            Theme.Apply();
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            SplashWindow splash = new();
            splash.Show();
            try
            {
                Start();
#if DEBUG
                // Keeps the splash visible long enough to preview it.
                DateTime hold = DateTime.UtcNow.AddMilliseconds(1500);
                while (DateTime.UtcNow < hold)
                {
                    Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background);
                    System.Threading.Thread.Sleep(20);
                }
#endif
                MainWindow!.Show();
                ShutdownMode = ShutdownMode.OnMainWindowClose;
                _ = Updates.CheckOnStartupAsync(force: PreviewUpdates);
            }
            catch (Exception ex)
            {
                splash.Close();
                MessageBox.Show($"HuntSmith could not start.{Environment.NewLine}{ex.Message}", "HuntSmith",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(1);
                return;
            }
            splash.Close();
            ILogger<App> startup = log!.For<App>();
            startup.LogInformation("HuntSmith started.");
            if (!System.IO.File.Exists(log.Path))
            {
                startup.LogWarning("The log file could not be created. Mod operations are still available.");
            }
        }

        private void Start()
        {
            string root = System.IO.Path.Combine(AppContext.BaseDirectory, "ModResources", "Rise");
            string worldRoot = System.IO.Path.Combine(AppContext.BaseDirectory, "ModResources", "World");
            string dataRoot = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HuntSmith");
            ModInstallStateStore installState = new(System.IO.Path.Combine(dataRoot, "mod-installations.json"));
            (GameModCatalog Catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> Handlers) =
                Core.Mods.Rise.RiseModRegistration.Create(root, stateStore: installState);
            (GameModCatalog Catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> Handlers) world =
                Core.Mods.World.WorldModRegistration.Create(worldRoot, installState);
            Core.Catalog.GameModCatalog catalog = new(
                [.. Catalog.Games, .. world.Catalog.Games],
                [.. Catalog.Games.SelectMany(game => Catalog.GetMods(game.Id)),
                    .. world.Catalog.Games.SelectMany(game => world.Catalog.GetMods(game.Id))]);
            IReadOnlyDictionary<(string GameId, string ModId), IModHandler> handlers =
                Handlers.Concat(world.Handlers).ToDictionary(pair => pair.Key, pair => pair.Value);
            GameInstallationResolver resolver = new(
                new Dictionary<string, string>
                {
                    ["rise"] = "MonsterHunterRise.exe",
                    ["world"] = "MonsterHunterWorld.exe"
                });
            ThemeSettingsStore settings = new(ThemeSettingsStore.DefaultPath);
            log = new AppLog(System.IO.Path.Combine(dataRoot, "Logs"));
            ModOperationService operations = new(catalog, handlers,
                log.For<Core.Operations.ModOperationService>(), resolver);
            static string? SteamPath()
            {
                return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string
                ?? Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null) as string;
            }

            MainWindowViewModel model = new(catalog, handlers, operations, resolver, root,
                log.For<ViewModels.MainWindowViewModel>(), log.Path,
                new Dictionary<string, IGameInstallationDetector>
                {
                    ["rise"] = new SteamInstallationDetector(SteamPath, resolver, "rise", "1446780",
                        log.For<SteamInstallationDetector>()),
                    ["world"] = new SteamInstallationDetector(SteamPath, resolver, "world", "582010",
                        log.For<SteamInstallationDetector>())
                },
                new Dictionary<string, IGameBackupService>
                {
                    ["rise"] = new SteamUserdataBackupService(SteamPath,
                        () => resolver.IsGameRunning("rise"), "Monster Hunter Rise", "1446780"),
                    ["world"] = new SteamUserdataBackupService(SteamPath,
                        () => resolver.IsGameRunning("world"), "Monster Hunter: World", "582010", "remote")
                },
                backupRoot: System.IO.Path.Combine(dataRoot, "userdata"),
                                    foldersPath: System.IO.Path.Combine(
                                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HuntSmith", "folders.json"),
                settings: settings,
                installState: installState);
            log.Status += (level, message) => Dispatcher.BeginInvoke(() => model.ShowLogStatus(level, message));
            MainWindow = new MainWindow
            {
                DataContext = model
            };
        }

        protected override void OnExit(ExitEventArgs e)
        {
            updateHttp.Dispose();
            log?.Dispose();
            base.OnExit(e);
        }
    }

}
