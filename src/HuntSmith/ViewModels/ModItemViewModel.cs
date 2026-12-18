using CommunityToolkit.Mvvm.ComponentModel;
using HuntSmith.Core.Catalog;
using HuntSmith.Core.Mods.Rise;
using HuntSmith.Core.Operations;

namespace HuntSmith.ViewModels;

public partial class ModItemViewModel(ModItemModel model, IModHandler? handler,
    IReadOnlyDictionary<string, string>? modNames = null) : ObservableObject
{
    public ModItemModel Model { get; } = model;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VersionText))]
    [NotifyPropertyChangedFor(nameof(HasAdditionalInfo))]
    private string? installedVersion;
    public string VersionText => $"Current Version {InstalledVersion ?? Model.Version}";
    public IReadOnlyList<string> Requirements { get; } = model.PrerequisiteIds
        .Select(id => modNames is not null && modNames.TryGetValue(id, out string? name) ? name : id)
        .ToArray();
    public bool HasRequirements => Requirements.Count > 0;
    public bool HasDetails => !string.IsNullOrWhiteSpace(Model.Details);
    public bool HasAdditionalInfo => HasRequirements || HasDetails ||
        !string.IsNullOrWhiteSpace(InstalledVersion) || !string.IsNullOrWhiteSpace(Model.Version);
    public object? Options { get; private set; } = handler switch
    {
        IConfigurableMod<TeleportOptions> teleport => teleport.CreateDefaults(),
        IConfigurableMod<DropRatesOptions> dropRates => dropRates.CreateDefaults(),
        _ => null
    };

    public bool Configurable => Options is not null;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(DetailsToggleText))]
    private bool isDetailsExpanded;
    public string DetailsToggleText => IsDetailsExpanded ? "Hide details" : "More details";
    [ObservableProperty] private bool selected;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(StatusText))]
    private ModInstallationStatus status = ModInstallationStatus.Unknown;
    public string StatusText => Status switch
    {
        ModInstallationStatus.NotInstalled => "Not installed",
        ModInstallationStatus.Installed => "Current",
        ModInstallationStatus.UpdateAvailable => "Update available",
        ModInstallationStatus.Modified => "Modified",
        ModInstallationStatus.Legacy => "Legacy install",
        ModInstallationStatus.NewerVersion => "Newer installed",
        _ => Status.ToString()
    };

    public IReadOnlyList<string> SaveOption(object choice)
    {
        object? option = choice switch
        {
            string gesture when handler is IConfigurableMod<TeleportOptions> => new TeleportOptions(gesture),
            DropRateVariant variant when handler is IConfigurableMod<DropRatesOptions> => new DropRatesOptions(variant),
            _ => null
        };
        IReadOnlyList<string> errors = (handler, option) switch
        {
            (IConfigurableMod<TeleportOptions> teleport, TeleportOptions value) => teleport.Validate(value),
            (IConfigurableMod<DropRatesOptions> dropRates, DropRatesOptions value) => dropRates.Validate(value),
            _ => ["Choose a valid option."]
        };
        if (errors.Count == 0)
        {
            Options = option;
        }

        return errors;
    }
}
