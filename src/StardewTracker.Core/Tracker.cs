using System.ComponentModel;

namespace StardewTracker.Core;

/// <summary>All the pages for one saved game. Saves by itself whenever something changes.</summary>
public sealed class Tracker : INotifyPropertyChanged
{
    public const string AnySeason = "Any season";

    private static readonly Category[] SeasonalCategories = [Category.Fishing, Category.Farming, Category.Foraging];
    private static readonly Category[] OtherCategories = [Category.Animals, Category.ArtisanGoods, Category.Other];

    private readonly SaveSlot _save;
    private readonly IReadOnlyList<Goal> _goals;
    private readonly ILookup<(string Place, string Part), Goal> _parts;
    private string _saveError = "";

    public Tracker(IReadOnlyList<GameItem> items, SaveSlot save)
    {
        _save = save;
        _goals = items.SelectMany(item => item.Needs.Select(need => new Goal(item, need))).ToList();
        _parts = _goals.ToLookup(PartOf);

        foreach (var goal in _goals)
        {
            if (!save.Counts.TryGetValue(goal.Id, out var have))
                continue;
            goal.Have = have;
            save.Counts[goal.Id] = goal.Have; // Never more than the goal needs.
        }

        foreach (var bundle in _parts.Where(part => part.First().Need.Pick > 0))
            UpdateCovered(bundle);

        foreach (var goal in _goals)
        {
            goal.PropertyChanged += (_, change) =>
            {
                if (change.PropertyName == nameof(Goal.Have))
                    OnHaveChanged(goal);
            };
        }

        Pages =
        [
            .. Enum.GetValues<Season>().Select(season =>
                BuildPage(season.ToString(), SeasonalCategories,
                    item => item.Seasons.Count == 0 || item.Seasons.Contains(season))),
            BuildPage(AnySeason, SeasonalCategories, item => item.Seasons.Count == 0),
            BuildPage("Mining", [Category.Mining]),
            BuildPage("Artifacts", [Category.Artifacts]),
            BuildPage("Other", OtherCategories),
        ];

        foreach (var page in Pages)
        {
            page.Opened += () => Open(page);
            foreach (var tab in page.Categories)
                tab.Opened += () => OpenCategory(tab.Category);
            page.ShowCategory(Category.Fishing);
        }

        OpenPage = Pages[0];
        OpenPage.Show(true);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public IReadOnlyList<Page> Pages { get; }

    public Page OpenPage { get; private set; }

    public int Total => _goals.Count;

    public int Done => _goals.Count(goal => goal.IsSettled);

    public string Progress => $"{Done} of {Total} done";

    /// <summary>Why the last save failed, or empty when it worked.</summary>
    public string SaveError
    {
        get => _saveError;
        private set
        {
            _saveError = value;
            Notify(nameof(SaveError));
        }
    }

    /// <summary>Opens the same tabs that are open in another tracker.</summary>
    public void OpenSameTabsAs(Tracker other)
    {
        foreach (var (page, otherPage) in Pages.Zip(other.Pages))
        {
            if (otherPage.OpenCategory is { } tab)
                page.ShowCategory(tab.Category);
        }

        Open(Pages.First(page => page.Title == other.OpenPage.Title));
    }

    private Page BuildPage(string title, Category[] shown, Func<GameItem, bool>? belongs = null)
    {
        var categories = _goals
            .Where(goal => shown.Contains(goal.Item.Category) && (belongs is null || belongs(goal.Item)))
            .GroupBy(goal => goal.Item.Category)
            .OrderBy(group => group.Key)
            .Select(group => new CategoryTab(group.Key, BuildPlaces(group)))
            .ToList();
        return new Page(title, categories);
    }

    private List<PlaceGroup> BuildPlaces(IEnumerable<Goal> goals) => goals
        .GroupBy(goal => goal.Need.Place)
        .OrderBy(group => group.Key != "Community Center")
        .ThenBy(group => group.Key, StringComparer.Ordinal)
        .Select(group => new PlaceGroup(group.Key, BuildParts(group)))
        .ToList();

    private List<PartGroup> BuildParts(IEnumerable<Goal> goals) => goals
        .GroupBy(PartOf)
        .OrderBy(group => group.Key.Part, StringComparer.Ordinal)
        .Select(group => new PartGroup(group.Key.Part, group
            .OrderBy(goal => goal.Item.Where, StringComparer.OrdinalIgnoreCase)
            .ThenBy(goal => goal.Name, StringComparer.OrdinalIgnoreCase), _parts[group.Key]))
        .ToList();

    private static (string Place, string Part) PartOf(Goal goal) => (goal.Need.Place, goal.Need.Part);

    /// <summary>When a bundle that takes any few items has enough, the rest of it isn't needed.</summary>
    private static void UpdateCovered(IEnumerable<Goal> bundle)
    {
        var goals = bundle.ToList();
        var hasEnough = goals.Count(goal => goal.IsDone) >= goals[0].Need.Pick;
        foreach (var goal in goals)
            goal.IsCovered = hasEnough && !goal.IsDone;
    }

    private void Open(Page page)
    {
        OpenPage = page;
        foreach (var other in Pages)
            other.Show(other == page);
        Notify(nameof(OpenPage));
    }

    /// <summary>Opens a category on every page that has it, so it is still open after switching season.</summary>
    private void OpenCategory(Category category)
    {
        foreach (var page in Pages)
            page.ShowCategory(category);
    }

    private void OnHaveChanged(Goal goal)
    {
        if (goal.Need.Pick > 0)
            UpdateCovered(_parts[PartOf(goal)]);

        // Ids that aren't in this version's item list stay in the save, so they are never lost.
        if (goal.Have > 0)
            _save.Counts[goal.Id] = goal.Have;
        else
            _save.Counts.Remove(goal.Id);

        Notify(nameof(Done));
        Notify(nameof(Progress));

        try
        {
            _save.Write();
            SaveError = "";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            SaveError = $"Couldn't save your progress: {error.Message}";
        }
    }

    private void Notify(string property) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}
