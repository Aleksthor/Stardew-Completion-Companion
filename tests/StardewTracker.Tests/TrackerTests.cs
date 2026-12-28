using StardewTracker.Core;
using Xunit;

namespace StardewTracker.Tests;

public sealed class TrackerTests : IDisposable
{
    private static readonly GameItem Catfish = new()
    {
        Name = "Catfish",
        Category = Category.Fishing,
        Seasons = [Season.Spring, Season.Fall],
        Needs =
        [
            new Need { Place = "Museum" },
            new Need { Place = "Community Center", Part = "River Fish Bundle" },
        ],
    };

    private static readonly GameItem Quartz = new()
    {
        Name = "Quartz",
        Category = Category.Mining,
        Needs = [new Need { Place = "Museum" }],
    };

    private readonly string _folder = Directory.CreateTempSubdirectory().FullName;

    private string SavePath => Path.Combine(_folder, "saves", "progress.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private Tracker Open() => new([Catfish, Quartz], new ProgressStore(SavePath));

    private static SeasonTab Tab(Tracker tracker, string title) =>
        tracker.Seasons.Single(season => season.Title == title);

    [Fact]
    public void ItemsLandInTheirSeasonsAndTheRestInAnySeason()
    {
        var tracker = Open();

        Assert.Equal(["Spring", "Summer", "Fall", "Winter", "Any season"], tracker.Seasons.Select(s => s.Title));
        Assert.Equal([2, 0, 2, 0, 1], tracker.Seasons.Select(s => s.Total));
    }

    [Fact]
    public void ACategoryIsSplitByPlaceWithTheCommunityCenterFirst()
    {
        var fishing = Assert.Single(Tab(Open(), "Spring").Categories);

        Assert.Equal(["Community Center", "Museum"], fishing.Places.Select(p => p.Title));
    }

    [Fact]
    public void TickingInOneSeasonTicksTheOtherButNotOtherPlaces()
    {
        var tracker = Open();

        Tab(tracker, "Spring").Categories[0].Places[0].Goals[0].IsDone = true;

        Assert.Equal("1 / 2", Tab(tracker, "Fall").Progress);
        Assert.False(Tab(tracker, "Fall").Categories[0].Places[1].Goals[0].IsDone);
        Assert.Equal(1, tracker.Done);
    }

    [Fact]
    public void ProgressIsStillThereNextTimeAndCanBeUndone()
    {
        Tab(Open(), "Any season").Goals[0].IsDone = true;
        var second = Open();
        Assert.True(Tab(second, "Any season").Goals[0].IsDone);

        Tab(second, "Any season").Goals[0].IsDone = false;
        Assert.Equal(0, Open().Done);
    }

    [Fact]
    public void AnUnreadableSaveIsKeptAside()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
        File.WriteAllText(SavePath, "{ not json");

        Assert.Equal(0, Open().Done);
        Assert.Equal("{ not json", File.ReadAllText(SavePath + ".broken"));
    }

    [Fact]
    public void OnceABundleHasEnoughTheRestCountAsDoneUntilOneIsUnticked()
    {
        var items = new[] { "Crab", "Clam", "Snail" }.Select(name => new GameItem
        {
            Name = name,
            Category = Category.Fishing,
            Needs = [new Need { Place = "Community Center", Part = "Crab Pot Bundle", Pick = 2 }],
        }).ToList();
        var tracker = new Tracker(items, new ProgressStore(SavePath));
        var goals = Tab(tracker, "Any season").Goals;

        goals[0].IsDone = true;
        Assert.Equal(1, tracker.Done);
        goals[1].IsDone = true;
        Assert.Equal(3, tracker.Done);
        Assert.False(goals[2].IsDone);
        Assert.Equal(3, new Tracker(items, new ProgressStore(SavePath)).Done);

        goals[0].IsDone = false;
        Assert.Equal(1, tracker.Done);
    }

    [Fact]
    public void BoxesAreSortedByWhereToGetTheItem()
    {
        var items = new[] { ("Tuna", "River"), ("Sardine", "Ocean"), ("Eel", "River") }.Select(fish => new GameItem
        {
            Name = fish.Item1,
            Category = Category.Fishing,
            Where = fish.Item2,
            Needs = [new Need { Place = "Fishing collection" }],
        }).ToList();
        var tracker = new Tracker(items, new ProgressStore(SavePath));

        Assert.Equal(["Sardine", "Eel", "Tuna"], Tab(tracker, "Any season").Categories[0].Places[0].Goals.Select(g => g.Name));
    }
}
