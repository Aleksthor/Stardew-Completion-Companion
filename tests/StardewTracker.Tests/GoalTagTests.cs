using StardewTracker.Core;
using Xunit;

namespace StardewTracker.Tests;

public class GoalTagTests
{
    private static Goal Box(string where, string weather = "", int count = 1, string note = "") => new(
        new GameItem { Name = "Thing", Category = Category.Fishing, Where = where, Weather = weather, Needs = [] },
        new Need { Place = "Somewhere", Count = count, Note = note });

    [Theory]
    [InlineData("Ocean", "Ocean:Ocean", "")]
    [InlineData("Mountain Lake, near the log", "Mountain Lake:Lake", "near the log")]
    [InlineData("River, Mountain Lake, Ginger Island North & West (freshwater)", "River:River Mountain Lake:Lake Ginger Island:Island", "")]
    [InlineData("Rivers, lakes and ponds", "Rivers:River Lakes and ponds:Lake", "")]
    [InlineData("The Mines, floor 100, or the Volcano Caldera", "The Mines:Mines", "floor 100, or the Volcano Caldera")]
    [InlineData("The Mines or Secret Woods: on the ground", "The Mines:Mines Secret Woods:Forest", "on the ground")]
    [InlineData("The Mines (Floors 1-39), Duggy and 5 more", "The Mines:Mines", "(Floors 1-39), Duggy and 5 more")]
    [InlineData("Artifact spots (Beach, Town), Bone Nodes", "Beach:Ocean Town:Town", "Artifact spots, Bone Nodes")]
    [InlineData("Pierre's shop, or an Oil Maker", "Pierre's shop:Town", "or an Oil Maker")]
    [InlineData("Keg: any fruit", "Keg:Machine", "any fruit")]
    [InlineData("Dwarf in the Mines: 2,500g", "The Mines:Mines", "Dwarf in the Mines: 2,500g")]
    [InlineData("Shop: 5,000g", "", "Shop: 5,000g")]
    public void PlacesBecomeTags(string where, string tags, string detail)
    {
        var box = Box(where);

        Assert.Equal(tags, string.Join(" ", box.Places.Select(tag => $"{tag.Text}:{tag.Kind}")));
        Assert.Equal(detail, box.Detail);
    }

    [Theory]
    [InlineData("Ocean", "", 1, "", 2, 0)]
    [InlineData("Ocean", "Any", 5, "", 1, 0)]
    [InlineData("Ocean, by the pier", "Any", 1, "", 1, 1)]
    [InlineData("Ocean, by the pier", "Any", 5, "", 1, 0)]
    [InlineData("Keg: hops", "", 1, "", 1, 2)]
    [InlineData("Keg: hops", "", 5, "any two", 1, 0)]
    [InlineData("Shop: 5g", "", 5, "any two", 0, 1)]
    public void ABoxNeverGetsMoreLinesThanFit(string where, string weather, int count, string note, int places, int detail)
    {
        var box = Box(where, weather, count, note);

        Assert.Equal((places, detail), (box.PlaceLines, box.DetailLines));
    }

    [Fact]
    public void EveryFishAndCropAndFindHasAPlaceTag() => Assert.All(
        ItemCatalog.Load().Where(item => item.Category is Category.Fishing or Category.Farming or Category.Foraging
            && item.Where != "Any rod or crab pot"),
        item => Assert.NotEmpty(new Goal(item, item.Needs[0]).Places));

    [Fact]
    public void ADishShowsItsIngredientsAsText()
    {
        var dish = ItemCatalog.Load().First(item => item.Category == Category.Cooking);

        Assert.Equal((0, dish.Where), (new Goal(dish, dish.Needs[0]).Places.Count, new Goal(dish, dish.Needs[0]).Detail));
    }
}
