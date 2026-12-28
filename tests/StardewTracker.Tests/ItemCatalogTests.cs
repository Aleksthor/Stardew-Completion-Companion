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
    [InlineData("Cooking collection", 81)]
    [InlineData("Cooking ingredients", 82)]
    [InlineData("Rarecrows", 8)]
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

    [Theory]
    [InlineData("Chub", "Spring")]
    [InlineData("Green Algae", "Winter")]
    [InlineData("Seaweed", "Summer")]
    [InlineData("Sea Jelly", "Fall")]
    [InlineData("Clay", "Farm supplies")]
    [InlineData("Jelly", "Artisan goods")]
    [InlineData("Wool", "Animals")]
    [InlineData("Rarecrow #5", "Spring")]
    [InlineData("Rarecrow #6", "Rarecrows")]
    [InlineData("Rarecrow #5", "Rarecrows")]
    [InlineData("Rarecrow #5", "Festivals")]
    [InlineData("Midnight Squid", "Festivals")]
    [InlineData("Maki Roll", "Cooking")]
    public void ItemsShowWhereYouWouldLookForThem(string name, string page)
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        var tracker = new Tracker(Items, new SaveLibrary(folder).Current);
        Directory.Delete(folder, recursive: true);

        Assert.Contains(tracker.Pages.Single(p => p.Title == page).Goals, goal => goal.Name == name);
    }

    [Fact]
    public void ThereIsJustEnoughOfEveryIngredientToMakeEveryDishOnce()
    {
        var used = Items.SelectMany(item => item.Uses).GroupBy(use => use.Key, use => use.Value)
            .ToDictionary(group => group.Key, group => group.Sum());
        var listed = Items.SelectMany(item => item.Needs.Where(need => need.Place == "Cooking ingredients")
            .Select(need => (item.Name, need.Count))).ToDictionary();

        Assert.Equal(listed.OrderBy(pair => pair.Key), used.OrderBy(pair => pair.Key));
    }

    [Fact]
    public void EveryGoalIsOnAPage()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        var tracker = new Tracker(Items, new SaveLibrary(folder).Current);
        Directory.Delete(folder, recursive: true);

        Assert.Equal(tracker.Total, tracker.Pages.SelectMany(page => page.Goals).Distinct().Count());
    }

    [Fact]
    public void OnlySeasonalSectionsAndFestivalsDependOnTheSeason() => Assert.All(
        Items.Where(item => item.Category is not (Category.Fishing or Category.Farming or Category.Foraging or Category.Festivals) && item.Festival is null),
        item => Assert.Empty(item.Seasons));

    [Fact]
    public void EverythingUnderFestivalsIsFromAFestival() => Assert.All(
        Items.Where(item => item.Category == Category.Festivals), item => Assert.NotNull(item.Festival));

    [Fact]
    public void AFestivalIsInOneOfItsItemsSeasons() => Assert.All(
        Items.Where(item => item.Festival is not null), item => Assert.Contains(item.Festival!.Season, item.Seasons));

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
