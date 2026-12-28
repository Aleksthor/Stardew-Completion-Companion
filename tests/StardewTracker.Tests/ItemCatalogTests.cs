using StardewTracker.Core;
using Xunit;

namespace StardewTracker.Tests;

public sealed class ItemCatalogTests
{
    private static readonly IReadOnlyList<GameItem> Items = ItemCatalog.Load();

    // How many each collection has in Stardew Valley 1.6. The Community Center's is every
    // item its 26 standard item bundles list, plus the four Vault payments.
    [Theory]
    [InlineData("Community Center", 128)]
    [InlineData("Abandoned JojaMart", 6)]
    [InlineData("Fishing collection", 72)]
    [InlineData("Museum", 95)]
    [InlineData("Shipping collection", 154)]
    public void EveryPlaceHasAllItsItems(string place, int count) =>
        Assert.Equal(count, Items.SelectMany(item => item.Needs).Count(need => need.Place == place));

    [Fact]
    public void EveryGoalHasItsOwnId()
    {
        var ids = Items.SelectMany(item => item.Needs.Select(need => new Goal(item, need, false).Id)).ToList();

        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void BundlesThatTakeAnyFewItemsOfferMoreThanTheyTake()
    {
        var bundles = Items.SelectMany(item => item.Needs).Where(need => need.Pick > 0)
            .GroupBy(need => (need.Place, need.Part));

        Assert.All(bundles, bundle =>
        {
            Assert.Single(bundle.Select(need => need.Pick).Distinct());
            Assert.True(bundle.Count() > bundle.First().Pick);
        });
    }
}
