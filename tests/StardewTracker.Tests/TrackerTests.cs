using StardewTracker.Core;
using Xunit;

namespace StardewTracker.Tests;

public sealed class TrackerTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory().FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static GameItem Item(string name, Category category, Season[] seasons, params Need[] needs) =>
        new() { Name = name, Category = category, Seasons = seasons, Needs = needs };

    private static readonly GameItem[] Items =
    [
        Item("Catfish", Category.Fishing, [Season.Spring, Season.Fall],
            new Need { Place = "Museum" }, new Need { Place = "Community Center", Part = "River Fish Bundle" }),
        Item("Parsnip", Category.Farming, [Season.Spring], new Need { Place = "Crops", Count = 15 }),
        Item("Yam", Category.Farming, [Season.Fall], new Need { Place = "Crops", Count = 15 }),
        Item("Hay", Category.Farming, [], new Need { Place = "Crops" }),
        Item("Clay", Category.FarmSupplies, [], new Need { Place = "Shipping collection" }),
        Item("Quartz", Category.Mining, [], new Need { Place = "Museum" }),
        Item("Anchor", Category.Artifacts, [], new Need { Place = "Museum" }),
    ];

    private Tracker Open(params GameItem[] items) =>
        new(items.Length > 0 ? items : Items, new SaveLibrary(_folder).Current);

    private static string WithTags(Checklist list) => $"{list.Title}: {string.Join(", ", list.Tags.Select(tag => tag.Text))}";

    private static Page PageOf(Tracker tracker, string title) => tracker.Pages.Single(page => page.Title == title);

    [Fact]
    public void AllYearItemsShowInEverySeasonAndTheRestHaveTheirOwnPages()
    {
        var tracker = Open();

        Assert.Equal(["Seasons", "All year"], tracker.Menu.Select(group => group.Title));
        Assert.Equal(["Spring", "Summer", "Fall", "Winter", "Mining", "Artifacts", "Animals", "Artisan goods", "Farm supplies", "Festivals", "Rarecrows", "Cooking"],
            tracker.Pages.Select(page => page.Title));
        Assert.Equal([4, 1, 4, 1, 1, 1, 0, 0, 1, 0, 0, 0], tracker.Pages.Select(page => page.Total));
    }

    [Fact]
    public void ACollectionThatIsAlsoOnOtherPagesLeadsToAllOfIt()
    {
        Need ship = new() { Place = "Shipping collection" };
        var tracker = Open(Item("Clay", Category.FarmSupplies, [], ship), Item("Leek", Category.Foraging, [Season.Spring], ship));

        var place = PageOf(tracker, "Farm supplies").Categories[0].Sections[0].Places[0];

        Assert.Equal(["Leek", "Clay"], tracker.ShowBundle(place.More!.Place, place.More.Part).Spots.Select(spot => spot.Goals[0].Name));
        Assert.All(PageOf(Open(), "Mining").Categories[0].Sections[0].Places, only => Assert.NotNull(only.More));
        Assert.All(PageOf(Open(), "Farm supplies").Categories[0].Sections[0].Places, only => Assert.Null(only.More));
    }

    [Fact]
    public void ACategoryIsSplitByPlaceWithTheCommunityCenterFirst()
    {
        var fishing = PageOf(Open(), "Spring").Categories[0];

        Assert.Equal(["Community Center", "Museum"], fishing.Sections[0].Places.Select(place => place.Title));
    }

    [Fact]
    public void ABundleHasItsOwnPartThatCountsAllItsItemsOnEveryTab()
    {
        Need Bundle(string part, int pick = 0) => new() { Place = "Community Center", Part = part, Pick = pick };
        var tracker = Open(
            Item("Cherry", Category.Farming, [Season.Spring], Bundle("Artisan Bundle", 2)),
            Item("Apple", Category.Farming, [Season.Fall], Bundle("Artisan Bundle", 2)),
            Item("Peach", Category.Farming, [Season.Summer], Bundle("Artisan Bundle", 2)),
            Item("Parsnip", Category.Farming, [Season.Spring], Bundle("Spring Crops Bundle")));
        var parts = PageOf(tracker, "Spring").Categories[0].Sections[0].Places[0].Parts;

        Assert.Equal(["Artisan Bundle", "Spring Crops Bundle"], parts.Select(part => part.Title));
        Assert.Equal("Cherry", Assert.Single(parts[0].Goals).Name);

        PageOf(tracker, "Fall").Goals[0].IsDone = true;
        Assert.Equal("1 / 2 in total", parts[0].WholeProgress);
        Assert.False(parts[0].IsComplete);

        PageOf(tracker, "Summer").Goals[0].IsDone = true;
        Assert.True(parts[0].IsComplete);
        Assert.True(parts[0].Goals[0].IsCovered);
    }

    [Fact]
    public void SwitchingSeasonKeepsTheSameCategoryOpen()
    {
        var tracker = Open();
        PageOf(tracker, "Spring").Categories.Single(tab => tab.Category == Category.Farming).IsOpen = true;

        PageOf(tracker, "Fall").IsOpen = true;
        Assert.Equal("Fall", tracker.OpenPage.Title);
        Assert.Equal(Category.Farming, tracker.OpenPage.OpenCategory?.Category);

        // Mining and Farm supplies have no farming, but going back to a season still remembers it.
        PageOf(tracker, "Farm supplies").IsOpen = true;
        PageOf(tracker, "Farm supplies").Categories[0].IsOpen = true;
        PageOf(tracker, "Mining").IsOpen = true;
        Assert.Equal(Category.Mining, tracker.OpenPage.OpenCategory?.Category);
        PageOf(tracker, "Spring").IsOpen = true;
        Assert.Equal(Category.Farming, tracker.OpenPage.OpenCategory?.Category);
        Assert.Single(tracker.Pages, page => page.IsOpen);
    }

    [Fact]
    public void DoneInOneSeasonIsDoneInTheOtherButNotForOtherPlaces()
    {
        var tracker = Open();

        PageOf(tracker, "Spring").Categories[0].Sections[0].Places[0].Goals[0].IsDone = true;

        Assert.Equal(1, PageOf(tracker, "Fall").Done);
        Assert.False(PageOf(tracker, "Fall").Categories[0].Sections[0].Places[1].Goals[0].IsDone);
        Assert.Equal(1, tracker.Done);
    }

    [Fact]
    public void ACountedGoalIsDoneAtItsFullCountAndStaysWithinIt()
    {
        Goal Parsnip() => PageOf(Open(), "Spring").Goals.Single(goal => goal.Name == "Parsnip");
        var goal = Parsnip();

        goal.Have = 14;
        Assert.False(goal.IsDone);
        Assert.Equal("14 / 15", goal.CountText);

        goal.Have++;
        goal.Have++;
        Assert.True(goal.IsDone);
        Assert.Equal(15, goal.Have);
        Assert.Equal(15, Parsnip().Have);

        goal.IsDone = false;
        Assert.Equal(0, Parsnip().Have);
    }

    [Fact]
    public void OnceABundleHasEnoughTheRestCountAsDoneUntilOneIsUndone()
    {
        var items = new[] { "Crab", "Clam", "Snail" }.Select(name => Item(name, Category.Fishing, [],
            new Need { Place = "Community Center", Part = "Crab Pot Bundle", Pick = 2 })).ToArray();
        var tracker = Open(items);
        var goals = PageOf(tracker, "Winter").Goals;

        goals[0].IsDone = true;
        Assert.Equal(1, tracker.Done);
        goals[1].IsDone = true;
        Assert.Equal(3, tracker.Done);
        Assert.False(goals[2].IsDone);
        Assert.Equal(3, Open(items).Done);

        goals[0].IsDone = false;
        Assert.Equal(1, tracker.Done);
    }

    [Fact]
    public void BoxesAreSortedByWhereToGetTheItem()
    {
        var items = new[] { ("Tuna 10", "River"), ("Sardine", "Ocean"), ("Tuna 9", "River") }.Select(fish =>
            Item(fish.Item1, Category.Fishing, [], new Need { Place = "Fishing collection" }) with { Where = fish.Item2 });

        var place = PageOf(Open([.. items]), "Winter").Categories[0].Sections[0].Places[0];

        Assert.Equal(["Sardine", "Tuna 9", "Tuna 10"], place.Goals.Select(goal => goal.Name));
    }

    [Fact]
    public void DishesStayInTheOrderTheyAreListed()
    {
        var items = new[] { ("Stir Fry", "Kale"), ("Coleslaw", "Red Cabbage"), ("Omelet", "Any egg") }.Select(dish =>
            Item(dish.Item1, Category.Cooking, [], new Need { Place = "Cooking collection" }) with { Where = dish.Item2 });

        Assert.Equal(["Stir Fry", "Coleslaw", "Omelet"],
            PageOf(Open([.. items]), "Cooking").Categories[0].Sections[0].Places[0].Goals.Select(goal => goal.Name));
    }

    [Fact]
    public void ASeasonStartsWithWhatIsSeasonalAndEndsWithWhatIsAlwaysThere()
    {
        var tracker = Open();
        IEnumerable<(string, string)> Boxes(string page, int tab) => PageOf(tracker, page).Categories[tab].Sections
            .SelectMany(section => section.Goals.Select(goal => (section.Title, goal.Name)));

        Assert.Equal([("Seasonal", "Parsnip"), ("Every season", "Hay")], Boxes("Spring", 1));
        Assert.Equal([("Every season", "Hay")], Boxes("Summer", 0));
        Assert.Equal([("", "Quartz")], Boxes("Mining", 0));
    }

    [Fact]
    public void WhatWentIntoAMadeDishCountsAsCollectedUntilTheDishIsUndone()
    {
        GameItem Dish(string name, int corn) => Item(name, Category.Cooking, [], new Need { Place = "Cooking collection" })
            with { Uses = new Dictionary<string, int> { ["Corn"] = corn } };
        GameItem[] items = [Dish("Tortilla", 1), Dish("Fish Taco", 2),
            Item("Corn", Category.Farming, [Season.Fall], new Need { Place = "Cooking ingredients", Count = 3 })];
        var tracker = Open(items);
        var dishes = PageOf(tracker, "Cooking").Goals;
        var corn = PageOf(tracker, "Fall").Goals[0];

        dishes[1].IsDone = true;
        Assert.Equal(2, corn.Have);
        corn.Have--;
        Assert.Equal(2, corn.Have);
        Assert.Equal(2, PageOf(Open(items), "Fall").Goals[0].Have);

        // Corn counted by hand is what the dishes are made from, so it isn't counted twice.
        corn.Have = 3;
        dishes[0].IsDone = true;
        Assert.Equal(3, corn.Have);

        dishes[0].IsDone = dishes[1].IsDone = false;
        Assert.Equal(3, corn.Have);
        corn.IsDone = false;
        Assert.Equal(0, corn.Have);
        Assert.Equal(0, Open(items).Done);
    }

    [Fact]
    public void SearchFindsBoxesOnEveryPageAndSaysWhereTheyBelong()
    {
        var tracker = Open();

        var results = tracker.Search(" museum ");
        Assert.Equal("3 matches", results.Summary);
        Assert.Equal(["Fishing: Spring, Fall", "Mining: ", "Artifacts: "], results.Groups.Select(WithTags));

        var catfish = Assert.Single(tracker.Search("CAT").Groups);
        Assert.Equal(["River Fish Bundle", "Museum"], catfish.Parts.Select(part => part.Title));
        Assert.Equal(["Community Center", "0 / 3 in total"], catfish.Parts.Select(part => part.Caption));
        catfish.Goals[0].IsDone = true;
        Assert.Equal("1 / 2", catfish.Progress);
        Assert.Equal(1, PageOf(tracker, "Fall").Done);

        Assert.Single(tracker.Search("river catfish").Groups);
        Assert.Empty(tracker.Search("river parsnip").Groups);
    }

    [Fact]
    public void ALongSearchKeepsTheNamesThatMatch()
    {
        var items = Enumerable.Range(0, 100).Select(n => Item($"Dish {n}", Category.Cooking, [],
            new Need { Place = "Cooking collection" }) with { Where = "Kale" });

        var results = Open([.. items, Item("Kale", Category.Farming, [], new Need { Place = "Crops" })]).Search("kale");

        Assert.Equal("The first 60 of 101 matches", results.Summary);
        Assert.Equal(60, results.Groups.Sum(group => group.Total));
        Assert.Equal("Kale", results.Groups[0].Goals[0].Name);
    }

    [Fact]
    public void SearchResultsTakeThePlaceOfThePageUntilTheSearchIsCleared()
    {
        var model = new AppModel(Items, new SaveLibrary(_folder)) { HideDone = true };
        model.SearchText = "yam";
        Assert.Same(model.Results, model.Shown);
        Assert.False(model.IsHidingDone);

        model.Results!.Groups[0].Goals[0].IsDone = true;
        model.AddSave("Second farm");
        Assert.False(model.Results.Groups[0].Goals[0].IsDone);

        model.SearchText = "";
        Assert.Same(model.Tracker.OpenPage, model.Shown);
        Assert.True(model.IsHidingDone);
    }

    [Fact]
    public void ABundleShowsEverythingInItWithWhenToGetIt()
    {
        Need need = new() { Place = "Community Center", Part = "Dye Bundle", Pick = 2 };
        GameItem[] items = [Item("Beet", Category.Farming, [Season.Fall], need), Item("Duck Feather", Category.Animals, [], need),
            Item("Sunflower", Category.Farming, [Season.Summer, Season.Fall], need), Item("Aquamarine", Category.Mining, [], need)];
        var model = new AppModel(items, new SaveLibrary(_folder)) { HideDone = true };

        model.OpenBundle(PageOf(model.Tracker, "Fall").Categories[0].Sections[0].Places[0].Parts[0]);
        var bundle = model.Bundle!;
        Assert.Equal("takes any 2 of these 4", bundle.Rule);
        Assert.Equal(["Farming: Summer, Fall", "Farming: Fall", "Mining: Every season", "Animals: Every season"],
            bundle.Spots.Select(WithTags));
        Assert.All(bundle.Spots, spot => Assert.False(spot.CanOpen));
        Assert.False(model.IsHidingDone);

        bundle.Spots[0].Goals[0].IsDone = true;
        Assert.Equal("1 / 2 in total", bundle.Whole.WholeProgress);
        Assert.Equal(1, PageOf(model.Tracker, "Summer").Done);

        model.AddSave("Second farm");
        Assert.Equal("0 / 2 in total", model.Bundle!.Whole.WholeProgress);

        PageOf(model.Tracker, "Mining").IsOpen = true;
        Assert.Null(model.Bundle);
        Assert.True(model.IsHidingDone);
    }

    [Fact]
    public void FestivalsAreInTheOrderOfTheYearAndAlsoInTheirSeason()
    {
        Festival At(string name, Season season, int day, int last = 0) => new() { Name = name, Season = season, Day = day, LastDay = last };
        Need rarecrow = new() { Place = "Rarecrows" };
        var market = At("Night Market", Season.Winter, 15, 17);
        var tracker = Open(
            Item("Blobfish", Category.Fishing, [Season.Winter], new Need { Place = "Fishing collection" }) with { Festival = market },
            Item("Rarecrow #3", Category.Rarecrows, [], rarecrow),
            Item("Rarecrow #4", Category.Rarecrows, [Season.Winter], rarecrow) with { Festival = At("Festival of Ice", Season.Winter, 8) },
            Item("Rarecrow #1", Category.Rarecrows, [Season.Fall], rarecrow) with { Festival = At("Fair", Season.Fall, 16) });

        Assert.Equal(["Fair: Fall 16", "Festival of Ice: Winter 8", "Night Market: Winter 15 to 17"],
            PageOf(tracker, "Festivals").Categories[0].Sections[0].Places.Select(WithTags));

        var winter = PageOf(tracker, "Winter");
        Assert.Equal([Category.Fishing, Category.Festivals], winter.Categories.Select(tab => tab.Category));
        Assert.Equal(["Seasonal"], winter.Categories[1].Sections.Select(section => section.Title));
        Assert.Equal(2, winter.Total);

        // The rarecrows are together on their own page, wherever they come from.
        var rarecrows = PageOf(tracker, "Rarecrows").Categories[0].Sections[0].Places[0];
        Assert.Equal(["Fair: Fall 16", "Festival of Ice: Winter 8", "Any time: "],
            rarecrows.Parts.Select(WithTags));

        winter.Categories[0].Goals[0].IsDone = true;
        Assert.Equal(1, PageOf(tracker, "Festivals").Done);
        Assert.Equal(1, tracker.Search("night market").Groups[0].Done);

        var all = tracker.ShowBundle("Rarecrows", "");
        Assert.Equal("Rarecrows", all.Whole.Title);
        Assert.Equal(["Fair", "Festival of Ice", ""], all.Spots.Select(spot => spot.Caption));
        Assert.Equal(["Rarecrows: Fall 16", "Rarecrows: Winter 8", "Rarecrows: Every season"], all.Spots.Select(WithTags));
    }

    [Fact]
    public void EachSaveHasItsOwnProgressAndTheLastOneOpensAgain()
    {
        var model = new AppModel(Items, new SaveLibrary(_folder));
        PageOf(model.Tracker, "Mining").IsOpen = true;
        PageOf(model.Tracker, "Mining").Goals[0].IsDone = true;
        var first = model.CurrentSave;

        model.AddSave("Second farm");
        Assert.Equal(0, model.Tracker.Done);
        Assert.Equal("Mining", model.Tracker.OpenPage.Title);
        PageOf(model.Tracker, "Artifacts").Goals[0].IsDone = true;

        model.CurrentSave = first;
        Assert.True(PageOf(model.Tracker, "Mining").Goals[0].IsDone);
        Assert.False(PageOf(model.Tracker, "Artifacts").Goals[0].IsDone);

        model.CurrentSave = model.Saves.Single(save => save.Name == "Second farm");
        model.CurrentSave.Rename("Beach farm");
        var next = new AppModel(Items, new SaveLibrary(_folder));
        Assert.Equal("Beach farm", next.CurrentSave.Name);
        Assert.True(PageOf(next.Tracker, "Artifacts").Goals[0].IsDone);
    }

    [Fact]
    public void DeletingASaveOpensAnotherAndTheLastOneCannotGo()
    {
        var model = new AppModel(Items, new SaveLibrary(_folder));
        model.AddSave("Second farm");
        Assert.True(model.CanDeleteSave);

        model.DeleteCurrentSave();

        Assert.Equal("Save 1", model.CurrentSave.Name);
        Assert.False(model.CanDeleteSave);
        Assert.Throws<InvalidOperationException>(model.DeleteCurrentSave);
        Assert.Single(new SaveLibrary(_folder).Slots);
        Assert.Single(Directory.GetFiles(Path.Combine(_folder, "saves", "deleted")));
    }

    [Fact]
    public void TicksFromTheFirstVersionBecomeTheFirstSave()
    {
        File.WriteAllText(Path.Combine(_folder, "progress.json"),
            """["Parsnip|Community Center|Quality Crops Bundle", "Wine|Abandoned JojaMart|The Missing Bundle"]""");

        var save = new SaveLibrary(_folder).Current;
        var tracker = new Tracker(ItemCatalog.Load(), save);
        var done = tracker.Pages.SelectMany(page => page.Goals).Where(goal => goal.IsDone).Distinct();

        Assert.Equal([("Parsnip", 5), ("Wine", 1)], done.Select(goal => (goal.Name, goal.Have)));
        Assert.Equal([5, 1], save.Counts.Values);
    }

    [Fact]
    public void AnUnreadableSaveIsLeftAlone()
    {
        var saves = Directory.CreateDirectory(Path.Combine(_folder, "saves")).FullName;
        var broken = Path.Combine(saves, "broken.json");
        File.WriteAllText(broken, "{ not json");

        Open().Pages[0].Goals[0].IsDone = true;

        Assert.Equal("{ not json", File.ReadAllText(broken));
        Assert.Equal(1, Open().Done);
    }
}
