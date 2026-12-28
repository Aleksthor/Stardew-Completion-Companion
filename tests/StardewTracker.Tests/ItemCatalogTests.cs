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
    [InlineData("Movie Theater", 6)]
    [InlineData("Ship 15 of every crop", 28)]
    [InlineData("Island Field Office", 9)]
    [InlineData("Fishing collection", 72)]
    [InlineData("Museum", 95)]
    [InlineData("Shipping collection", 154)]
    public void EveryPlaceHasAllItsItems(string place, int count) =>
        Assert.Equal(count, Items.SelectMany(item => item.Needs).Count(need => need.Place == place));

    [Fact]
    public void EveryItemSaysWhereToGetItAndRodFishSayTheWeather()
    {
        Assert.All(Items, item => Assert.NotEmpty(item.Where));
        Assert.Equal(62, Items.Count(item => item.Weather is "Sunny" or "Rainy" or "Any" && item.Time.Length > 0));
    }

    [Fact]
    public void EveryGoalHasItsOwnId()
    {
        var ids = Items.SelectMany(item => item.Needs.Select(need => new Goal(item, need).Id)).ToList();

        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void MiningAndArtifactsAreTheSameAllYear() => Assert.All(
        Items.Where(item => item.Category is Category.Mining or Category.Artifacts),
        item => Assert.Empty(item.Seasons));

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
