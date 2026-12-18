using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HuntSmith.Core.Catalog;
using HuntSmith.Core.Mods.Deployment;
using HuntSmith.Core.Mods.Rise;
using HuntSmith.Core.Operations;
using HuntSmith.Services;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;

namespace HuntSmith.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly GameModCatalog catalog;
    private readonly IReadOnlyDictionary<(string, string), IModHandler> handlers;
    private readonly ModOperationService operations;
    private readonly GameInstallationResolver resolver;
    private readonly ILogger<MainWindowViewModel> logger;
    private readonly IReadOnlyDictionary<string, IGameInstallationDetector> detectors;
    private readonly IReadOnlyDictionary<string, IGameBackupService> backups;
    private readonly string backupRoot;
    private readonly string? foldersPath;
    private readonly ThemeSettingsStore? settings;
    private readonly ModInstallStateStore? installState;
    private int targetRevision;
    private readonly string logPath;
    private readonly Dictionary<string, string> folders = [];
    private ModItemViewModel? expandedModRow;
    private GameInstallation? installation;
    private CancellationTokenSource? refresh;

    public MainWindowViewModel(GameModCatalog catalog, IReadOnlyDictionary<(string, string), IModHandler> handlers,
        ModOperationService operations, GameInstallationResolver resolver, string resourceRoot,
        ILogger<MainWindowViewModel> logger, string logPath,
        IReadOnlyDictionary<string, IGameInstallationDetector>? detectors = null,
        IReadOnlyDictionary<string, IGameBackupService>? backups = null, string? backupRoot = null,
                string? foldersPath = null, ThemeSettingsStore? settings = null,
                ModInstallStateStore? installState = null)
    {
        this.settings = settings;
        this.foldersPath = foldersPath;
        this.installState = installState;
        if (foldersPath is not null)
        {
            try
            {
                Dictionary<string, string>? saved = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(
                            File.ReadAllText(foldersPath));
                if (saved is not null)
                {
                    foreach ((string? id, string? path) in saved)
                    {
                        folders[id] = path;
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
            }
        }
        this.catalog = catalog;
        this.handlers = handlers;
        this.operations = operations;
        this.resolver = resolver;
        this.logger = logger;
        this.detectors = detectors ?? new Dictionary<string, IGameInstallationDetector>();
        this.backups = backups ?? new Dictionary<string, IGameBackupService>();
        this.backupRoot = backupRoot ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HuntSmith", "userdata");
        this.logPath = logPath;
        GestureFile = Path.Combine(resourceRoot, "GestureLUT.data");
        string? selectedGameId = settings?.LoadSelectedGame();
        SelectedGame = Games.FirstOrDefault(game => game.Id == selectedGameId) ?? Games.FirstOrDefault();
    }

    public string GestureFile { get; }
    public IReadOnlyList<GameDefinition> Games => catalog.Games;
    public ObservableCollection<ModItemViewModel> Mods { get; } = [];
    public ObservableCollection<string> Results { get; } = [];

    [ObservableProperty] private GameDefinition? selectedGame;
    [ObservableProperty] private string folder = "No game folder selected";
    [ObservableProperty] private string feedback = "Choose a game folder to check mod status.";
    [ObservableProperty] private string? logStatusMessage;
    [ObservableProperty] private LogLevel logStatusLevel = LogLevel.None;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(Idle)), NotifyPropertyChangedFor(nameof(CanWrite)),
        NotifyPropertyChangedFor(nameof(CanDetectFolder)), NotifyPropertyChangedFor(nameof(CanBackup))]
    private bool busy;

    public bool Idle => !Busy;
    public bool CanWrite => Idle && installation is not null && Mods.Any(row => row.Selected);

    partial void OnSelectedGameChanged(GameDefinition? value)
    {
        settings?.SaveSelectedGame(value?.Id);
        OnPropertyChanged(nameof(CanDetectFolder));
        OnPropertyChanged(nameof(CanBackup));
        _ = SetFolderAsync(value is not null ? folders.GetValueOrDefault(value.Id) : null);
    }

    public bool CanDetectFolder { get => !Busy && !field && SelectedGame is { } game && detectors.ContainsKey(game.Id); private set; }

    public bool CanBackup => !Busy && SelectedGame is { } game && backups.ContainsKey(game.Id);

    [RelayCommand]
    private async Task BackupAsync()
    {
        if (!CanBackup || SelectedGame is not { } game)
        {
            return;
        }

        refresh?.Cancel();
        Busy = true;
        Feedback = $"Backing up {game.DisplayName} save data...";
        try
        {
            BackupResult result = await backups[game.Id].BackupAsync(Path.Combine(backupRoot, game.Id), default);
            Feedback = result.Message;
            logger.Log(result.Location is null ? LogLevel.Warning : LogLevel.Information,
                "Save backup for {GameId}: {Message}", game.Id, result.Message);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or
            System.Security.SecurityException or Win32Exception)
        {
            Feedback = "Save backup failed. See the log for details.";
            logger.LogError(ex, "Save backup failed for {GameId}", game.Id);
        }
        finally { Busy = false; }
    }

    public async Task DetectFolderAsync(Func<GameDefinition, string, bool> confirm, Action<string> notify)
    {
        if (!CanDetectFolder || SelectedGame is not { } game)
        {
            return;
        }

        int revision = targetRevision;
        CanDetectFolder = true;
        OnPropertyChanged(nameof(CanDetectFolder));
        try
        {
            string? path;
            try { path = await detectors[game.Id].FindFolderAsync(default); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                logger.LogWarning(ex, "Game folder detection failed for {GameId}", game.Id);
                if (IsCurrent())
                {
                    notify("Game folder detection failed. You can select the folder using Browse.");
                }

                return;
            }
            if (!IsCurrent())
            {
                return;
            }

            if (path is null)
            {
                notify($"No installation of {game.DisplayName} was found. You can select the folder using Browse.");
                return;
            }
            if (!confirm(game, path) || !IsCurrent())
            {
                return;
            }

            if (resolver.Resolve(game.Id, path) is not { } validated)
            {
                notify("The detected folder is no longer valid. The selected folder was not changed.");
                return;
            }
            await SetFolderAsync(validated.RootPath);
        }
        finally
        {
            CanDetectFolder = false;
            OnPropertyChanged(nameof(CanDetectFolder));
        }

        bool IsCurrent()
        {
            return !Busy && targetRevision == revision && SelectedGame == game;
        }
    }

    internal void LogInteraction(string action, string? detail = null)
    {
        logger.LogInformation(AppLog.UI, "{Action} {Detail}", action, detail);
    }

    internal void ShowLogStatus(LogLevel level, string message)
    {
        if (level == LogLevel.Information)
        {
            Feedback = message;
            return;
        }
        LogStatusLevel = level;
        LogStatusMessage = level >= LogLevel.Error ? $"Error: {message}" : $"Warning: {message}";
    }

    [RelayCommand]
    private void DismissLogStatus()
    {
        LogStatusLevel = LogLevel.None;
        LogStatusMessage = null;
    }

    [RelayCommand]
    private void ViewLog()
    {
        if (!File.Exists(logPath))
        {
            logger.LogWarning("No log file is available. Check access to the HuntSmith log folder.");
            return;
        }
        try
        {
            using Process? viewer = Process.Start(new ProcessStartInfo(logPath) { UseShellExecute = true });
        }
        catch (Win32Exception ex)
        {
            logger.LogInformation("Log viewer launch failed: {Reason}", ex.Message);
            logger.LogError("Could not open the log file. Open {LogPath} manually.", logPath);
        }
    }

    private void SaveFolders()
    {
        if (foldersPath is null)
        {
            return;
        }

        try
        {
            _ = Directory.CreateDirectory(Path.GetDirectoryName(foldersPath)!);
            File.WriteAllText(foldersPath, System.Text.Json.JsonSerializer.Serialize(folders));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not save the selected game folders");
        }
    }

    public Task SetFolderAsync(string? path)
    {
        return SetFolderAsync(path, clearResults: true);
    }

    private Task SetFolderAsync(string? path, bool clearResults)
    {
        if (Busy)
        {
            return Task.CompletedTask;
        }

        targetRevision++;
        refresh?.Cancel();
        installation = SelectedGame is { } game && path is not null ? resolver.Resolve(game.Id, path) : null;
        if (installation is { } target && folders.GetValueOrDefault(target.GameId) != target.RootPath)
        {
            folders[target.GameId] = target.RootPath;
            SaveFolders();
        }
        Folder = installation?.RootPath ?? "No game folder selected";
        Feedback = installation is not null
            ? catalog.GetMods(SelectedGame?.Id ?? "").Count == 0
                ? $"No mods are available for {SelectedGame?.DisplayName ?? "this game"} yet."
                : "Checking mod status..."
            : path is null
            ? "Choose a game folder to check mod status." : "That folder does not contain the selected game's executable.";
        if (clearResults)
        {
            Results.Clear();
        }

        Mods.Clear();
        expandedModRow = null;
        if (SelectedGame is { } selected)
        {
            IReadOnlyList<ModItemModel> mods = catalog.GetMods(selected.Id);
            Dictionary<string, string> modNames = mods.ToDictionary(mod => mod.Id, mod => mod.Name,
                StringComparer.Ordinal);
            foreach (ModItemModel mod in mods)
            {
                _ = handlers.TryGetValue((mod.GameId, mod.Id), out IModHandler? handler);
                ModItemViewModel row = new(mod, handler, modNames);
                row.PropertyChanged += (_, e) => OnModItemPropertyChanged(row, e);
                Mods.Add(row);
            }
        }
        OnPropertyChanged(nameof(CanWrite));
        return installation is null ? Task.CompletedTask : RefreshAsync();
    }

    private void OnModItemPropertyChanged(ModItemViewModel row, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ModItemViewModel.Selected))
        {
            OnPropertyChanged(nameof(CanWrite));
        }

        if (e.PropertyName != nameof(ModItemViewModel.IsDetailsExpanded))
        {
            return;
        }

        if (row.IsDetailsExpanded)
        {
            if (expandedModRow is not null && !ReferenceEquals(expandedModRow, row))
            {
                expandedModRow.IsDetailsExpanded = false;
            }

            expandedModRow = row;
        }
        else if (ReferenceEquals(expandedModRow, row))
        {
            expandedModRow = null;
        }
    }

    [RelayCommand]
    private void SelectAll()
    {
        bool select = Mods.Any(row => !row.Selected);
        foreach (ModItemViewModel row in Mods)
        {
            row.Selected = select;
        }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (installation is not { } target)
        {
            return;
        }

        refresh?.Cancel();
        using CancellationTokenSource request = new();
        refresh = request;
        try
        {
            if (await Task.Run(() => resolver.Resolve(target.GameId, target.RootPath)) is null)
            {
                if (!request.IsCancellationRequested)
                {
                    await SetFolderAsync(target.RootPath, clearResults: false);
                }

                return;
            }
            if (request.IsCancellationRequested)
            {
                return;
            }

            foreach (ModItemViewModel? row in Mods.ToArray())
            {
                ModInstallationStatus status = await Task.Run(() =>
                    operations.CheckInstallationStatusAsync(new(target, row.Model), request.Token));
                if (request.IsCancellationRequested)
                {
                    return;
                }

                row.Status = status;
                row.InstalledVersion = installState?.Get(target, row.Model)?.Version;
            }
            if (!request.IsCancellationRequested)
            {
                logger.LogInformation(AppLog.Display, "Mod status refreshed.");
            }
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        finally
        {
            if (ReferenceEquals(refresh, request))
            {
                refresh = null;
            }
        }
    }

    [RelayCommand]
    private Task InstallAsync()
    {
        return RunAsync(true);
    }

    public async Task RunAsync(bool install)
    {
        if (!CanWrite || installation is not { } target)
        {
            return;
        }

        ModItemViewModel[] selected = Mods.Where(row => row.Selected).ToArray();
        if (!install)
        {
            Array.Reverse(selected);
        }

        refresh?.Cancel();
        Busy = true;
        targetRevision++;
        Results.Clear();
        try
        {
            foreach (ModItemViewModel? row in selected)
            {
                Feedback = $"{(install ? "Installing" : "Uninstalling")} {row.Model.Name}...";
                ModOperationContext context = new(target, row.Model);
                object? options = row.Options;
                ModOperationResult result = await Task.Run(() => install ? options switch
                {
                    TeleportOptions teleport => operations.InstallAsync(context, teleport, default),
                    DropRatesOptions dropRates => operations.InstallAsync(context, dropRates, default),
                    _ => operations.InstallAsync(context, default)
                } : operations.UninstallAsync(context, default));
                Results.Add($"{row.Model.Name}: {result.Code}{(result.Message is { Length: > 0 } message ? $" - {message}" : "")}");
                LogLevel level = result.Code switch
                {
                    ModOperationCode.Succeeded => LogLevel.Information,
                    ModOperationCode.Failed => LogLevel.Error,
                    _ => LogLevel.Warning
                };
                logger.Log(level, "{ModName}: {Outcome}. {Reason}", row.Model.Name, result.Code, result.Message);
            }
        }
        finally { Busy = false; }
        await RefreshAsync();
    }
}
