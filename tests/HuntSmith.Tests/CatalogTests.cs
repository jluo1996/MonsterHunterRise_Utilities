using HuntSmith.Core.Catalog;
using Xunit;

namespace HuntSmith.Tests;

public class CatalogTests
{
    private static readonly GameDefinition Rise = new("rise", "Rise");
    private static readonly GameDefinition Other = new("other", "Other");
    private static readonly ModItemModel First = new("rise", "shared", "First", "");
    private static readonly ModItemModel Second = new("other", "shared", "Second", "");

    [Fact]
    public void GetMods_FiltersByGameEvenWhenModIdsMatch()
    {
        GameModCatalog catalog = new([Rise, Other], [First, Second]);
        Assert.Equal(First, Assert.Single(catalog.GetMods("rise")));
        Assert.Equal(Second, Assert.Single(catalog.GetMods("other")));
    }

    [Fact]
    public void GetMods_UnknownGameReturnsEmpty()
    {
        Assert.Empty(new GameModCatalog([Rise], [First]).GetMods("RISE"));
    }

    [Fact]
    public void Catalog_RejectsInvalidRegistration()
    {
        _ = Assert.Throws<ArgumentException>(() => new GameModCatalog([Rise, Rise], []));
        _ = Assert.Throws<ArgumentException>(() => new GameModCatalog([Rise], [First, First]));
        _ = Assert.Throws<ArgumentException>(() => new GameModCatalog([Rise], [Second]));
    }

    [Theory]
    [InlineData("1.0", "1.0.0", 0)]
    [InlineData("1.7.0.1", "1.7.0.0", 1)]
    [InlineData("1.2", "1.10", -1)]
    public void ModVersionsCompareNumericComponents(string left, string right, int expected)
    {
        Assert.Equal(expected, Math.Sign(ModVersion.Compare(left, right)));
    }
}
