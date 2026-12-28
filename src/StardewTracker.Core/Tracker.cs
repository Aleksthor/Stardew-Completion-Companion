using System.ComponentModel;
using System.Globalization;

namespace StardewTracker.Core;

/// <summary>All the pages for one saved game. Saves by itself whenever something changes.</summary>
public sealed class Tracker : INotifyPropertyChanged
{
    /// <summary>Where the dishes to make are, and what goes into them.</summary>
    private const string Dishes = "Cooking collection";
    private const string Ingredients = "Cooking ingredients";

    private static readonly Category[] SeasonalCategories =
        [Category.Fishing, Category.Farming, Category.Foraging, Category.Festivals];

    // Puts 2,500g before 10,000g.
    private static readonly StringComparer ByName =
        StringComparer.Create(CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);

    private readonly SaveSlot _save;
    private readonly IReadOnlyList<Goal> _goals;
    private readonly ILookup<(string Place, string Part), Goal> _parts;
    private readonly IReadOnlyList<Goal> _dishes;
    private readonly Dictionary<string, Goal> _ingredients;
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
            goal.Collected = have;
            save.Counts[goal.Id] = goal.Collected; // Never more than the goal needs.
        }

        _ingredients = _goals.Where(goal => goal.Need.Place == Ingredients).ToDictionary(goal => goal.Name);
        _dishes = _goals.Where(goal => goal.Need.Place == Dishes).ToList();
        foreach (var dish in _dishes.Where(dish => dish.IsDone))
            UpdateIngredients(dish);

        foreach (var bundle in _parts.Where(part => part.First().Need.Pick > 0))
            UpdateCovered(bundle);

        foreach (var goal in _goals)
        {
            goal.Edited += () => OnEdited(goal);
        }

        Menu =
        [
            new PageGroup("Seasons", [.. Enum.GetValues<Season>().Select(season =>
                BuildPage(season.ToString(), SeasonalCategories,
                    item => item.Seasons.Count == 0 || item.Seasons.Contains(season)))]),
            new PageGroup("All year", [.. Enum.GetValues<Category>()
                .Where(category => category == Category.Festivals || !SeasonalCategories.Contains(category))
                .Select(category => BuildPage(CategoryTab.TitleOf(category), [category]))]),
        ];
        Pages = [.. Menu.SelectMany(group => group.Pages)];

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

    /// <summary>The pages under the headings they have in the menu.</summary>
    public IReadOnlyList<PageGroup> Menu { get; }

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

    /// <summary>Finds every box whose item, ingredients, spot or bundle has all the typed words in it.</summary>
    public SearchResults Search(string text)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        bool Has(string where, string word) => where.Contains(word, StringComparison.CurrentCultureIgnoreCase);

        // Names come first, so they aren't what is left out when there are too many.
        var found = _goals
            .Where(goal => words.All(word => Has(goal.Name, word) || Has(goal.Item.Where, word)
                || (goal.Item.Festival is { } festival && Has(festival.Title, word)) || Has(goal.Need.Place, word) || Has(goal.Need.Part, word) || Has(goal.Need.Note, word)))
            .OrderByDescending(goal => words.All(word => Has(goal.Name, word)))
            .ToList();
        var groups = found.Take(SearchResults.Most)
            .GroupBy(goal => (goal.Item.Category, Seasons: SeasonsOf(goal.Item)))
            .OrderBy(group => group.Key.Category)
            .Select(group => new PlaceGroup(CategoryTab.TitleOf(group.Key.Category), BuildMixedParts(group))
            {
                Tags = SeasonalCategories.Contains(group.Key.Category) ? Tag.ForSeasons(group.First().Item) : [],
            })
            .ToList();
        return new SearchResults(text.Trim(), found.Count, groups);
    }

    /// <summary>Everything a bundle takes, from every page.</summary>
    public BundleView ShowBundle(string place, string part)
    {
        var whole = _parts[(place, part)];
        var spots = whole
            .GroupBy(goal => (goal.Item.Category, goal.Item.Festival, Seasons: SeasonsOf(goal.Item)))
            .OrderBy(group => group.Key.Category)
            .ThenBy(group => group.First().Item.Seasons.Select(season => (int)season).DefaultIfEmpty(int.MaxValue).First())
            .ThenBy(group => group.First().Item.Festival?.Day)
            .Select(group => new PartGroup(CategoryTab.TitleOf(group.Key.Category), InOrder(group), whole, group.Key.Festival?.Name ?? "")
            {
                Tags = group.Key.Festival is { } festival ? [Tag.ForDate(festival)] : Tag.ForSeasons(group.First().Item),
            })
            .ToList();
        return new BundleView(new PartGroup(part.Length > 0 ? part : place, whole, whole), spots);
    }

    private static string SeasonsOf(GameItem item) =>
        string.Join(", ", item.Seasons);

    private Page BuildPage(string title, Category[] shown, Func<GameItem, bool>? belongs = null)
    {
        var categories = shown
            .Select(category => (Category: category, Goals: _goals
                .Where(goal => BelongsIn(category, goal.Item) && (belongs is null || belongs(goal.Item))).ToList()))
            .Where(tab => tab.Goals.Count > 0)
            .Select(tab => new CategoryTab(tab.Category, BuildSections(tab.Category, tab.Goals, isSeason: belongs is not null)))
            .ToList();
        return new Page(title, categories);
    }

    /// <summary>Fish and rarecrows from a festival are listed with it too, and not just in their own section.</summary>
    private static bool BelongsIn(Category category, GameItem item) =>
        category == Category.Festivals ? item.Festival is not null : item.Category == category;

    /// <summary>In a season, what you could miss comes first and what is there all year goes below it.</summary>
    private List<Section> BuildSections(Category category, IReadOnlyList<Goal> goals, bool isSeason)
    {
        Func<IEnumerable<Goal>, List<PlaceGroup>> build = category switch
        {
            Category.Festivals => BuildFestivals,
            Category.Rarecrows => BuildRarecrows,
            _ => BuildPlaces,
        };
        if (!isSeason)
            return [new Section("", build(goals))];
        return goals
            .GroupBy(goal => goal.Item.Seasons.Count == 0)
            .OrderBy(group => group.Key)
            .Select(group => new Section(group.Key ? "Every season" : "Seasonal", build(group)))
            .ToList();
    }

    /// <summary>One group for each festival, in the order of the year.</summary>
    private List<PlaceGroup> BuildFestivals(IEnumerable<Goal> goals) => goals
        .GroupBy(goal => goal.Item.Festival!)
        .OrderBy(group => group.Key.Season)
        .ThenBy(group => group.Key.Day)
        .Select(group => new PlaceGroup(group.Key.Name, BuildMixedParts(group)) { Tags = [Tag.ForDate(group.Key)] })
        .ToList();

    /// <summary>All of them together, each with its festival. The ones you can get at any time are at the end.</summary>
    private List<PlaceGroup> BuildRarecrows(IEnumerable<Goal> goals)
    {
        var parts = goals
            .GroupBy(goal => goal.Item.Festival)
            .OrderBy(group => group.Key is null)
            .ThenBy(group => group.Key?.Season)
            .ThenBy(group => group.Key?.Day)
            .Select(group => new PartGroup(group.Key?.Name ?? "Any time", InOrder(group), group, group.Key is null ? "no festival needed" : "")
            {
                Tags = group.Key is { } festival ? [Tag.ForDate(festival)] : [],
            })
            .ToList();
        return parts.Count == 0 ? [] : [new PlaceGroup("Collect them all for the Deluxe Scarecrow", parts)];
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
        .Select(group => new PartGroup(group.Key.Part, InOrder(group), _parts[group.Key]) { CanOpen = true })
        .ToList();

    /// <summary>The parts of several places together, each saying which place it belongs to.</summary>
    private List<PartGroup> BuildMixedParts(IEnumerable<Goal> goals) => goals
        .GroupBy(PartOf)
        .OrderBy(group => group.Key.Place != "Community Center")
        .ThenBy(group => group.Key.Place, StringComparer.Ordinal)
        .ThenBy(group => group.Key.Part, StringComparer.Ordinal)
        .Select(group => group.Key.Part.Length == 0
            ? new PartGroup(group.Key.Place, InOrder(group), _parts[group.Key]) { CanOpen = true }
            : new PartGroup(group.Key.Part, InOrder(group), _parts[group.Key], group.Key.Place) { CanOpen = true })
        .ToList();

    /// <summary>By where to get the item. Dishes stay as they are listed: by friend, skill or date on TV.</summary>
    private static IEnumerable<Goal> InOrder(IEnumerable<Goal> goals) => goals
        .OrderBy(goal => goal.Item.Category == Category.Cooking ? "" : goal.Item.Where, StringComparer.OrdinalIgnoreCase)
        .ThenBy(goal => goal.Item.Category == Category.Cooking ? "" : goal.Name, ByName);

    private static (string Place, string Part) PartOf(Goal goal) => (goal.Need.Place, goal.Need.Part);

    /// <summary>When a bundle that takes any few items has enough, the rest of it isn't needed.</summary>
    private static void UpdateCovered(IEnumerable<Goal> bundle)
    {
        var goals = bundle.ToList();
        var hasEnough = goals.Count(goal => goal.IsDone) >= goals[0].Need.Pick;
        foreach (var goal in goals)
            goal.IsCovered = hasEnough && !goal.IsDone;
    }

    /// <summary>What went into a dish that is made counts as collected, and no longer when the dish is undone.</summary>
    private void UpdateIngredients(Goal dish)
    {
        foreach (var name in dish.Item.Uses.Keys)
        {
            if (_ingredients.TryGetValue(name, out var ingredient))
                ingredient.Used = _dishes.Where(other => other.IsDone).Sum(other => other.Item.Uses.GetValueOrDefault(name));
        }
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

    private void OnEdited(Goal goal)
    {
        if (goal.Need.Place == Dishes)
            UpdateIngredients(goal);
        if (goal.Need.Pick > 0)
            UpdateCovered(_parts[PartOf(goal)]);

        // Ids that aren't in this version's item list stay in the save, so they are never lost.
        if (goal.Collected > 0)
            _save.Counts[goal.Id] = goal.Collected;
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
