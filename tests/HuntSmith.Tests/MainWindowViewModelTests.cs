using HuntSmith.Core.Catalog;
using HuntSmith.Core.Operations;
using HuntSmith.Services;
using HuntSmith.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class MainWindowViewModelTests
{
    [Fact]
    public void SwitchingGamesReplacesRowsAndClearsSelection()
    {
        GameDefinition rise = new("rise", "Rise");
        GameDefinition other = new("other", "Other");
        GameModCatalog catalog = new([rise, other],
            [new("rise", "one", "One", ""), new("other", "two", "Two", "")]);
        Dictionary<(string, string), IModHandler> handlers = [];
        GameInstallationResolver resolver = new(new Dictionary<string, string>());
        ModOperationService operations = new(catalog, handlers, NullLogger<ModOperationService>.Instance, resolver);
        MainWindowViewModel model = new(catalog, handlers, operations, resolver, AppContext.BaseDirectory,
            NullLogger<MainWindowViewModel>.Instance, "");
        Assert.Equal("one", Assert.Single(model.Mods).Model.Id);
        model.Mods[0].Selected = true;
        model.SelectedGame = other;
        ModItemViewModel row = Assert.Single(model.Mods);
        Assert.Equal("two", row.Model.Id);
        Assert.False(row.Selected);
        Assert.False(model.CanWrite);
    }
}
