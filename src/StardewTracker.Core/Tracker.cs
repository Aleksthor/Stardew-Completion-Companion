using System.ComponentModel;

namespace StardewTracker.Core;

/// <summary>Everything the main window shows. Saves by itself whenever a goal is ticked or unticked.</summary>
public sealed class Tracker : INotifyPropertyChanged
{
    public const string AnySeason = "Any season";

    private readonly ProgressStore _store;
    private readonly IReadOnlyList<Goal> _goals;
    private readonly HashSet<string> _doneIds;
    private bool _hideDone;
    private string _saveError = "";

    public Tracker(IReadOnlyList<GameItem> items, ProgressStore store)
    {
        _store = store;
        _doneIds = store.Load();
        _goals = items
            .SelectMany(item => item.Needs.Select(need => (item, need)))
            .Select(pair => new Goal(pair.item, pair.need, isDone: false))
            .ToList();

        foreach (var goal in _goals)
        {
            goal.IsDone = _doneIds.Contains(goal.Id);
            goal.PropertyChanged += (_, _) => OnGoalChanged(goal);
        }

        Seasons =
        [
            .. Enum.GetValues<Season>().Select(season =>
                BuildSeason(season.ToString(), goal => goal.Item.Seasons.Contains(season))),
            BuildSeason(AnySeason, goal => goal.Item.Seasons.Count == 0),
        ];
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public IReadOnlyList<SeasonTab> Seasons { get; }

    public int Total => _goals.Count;

    public int Done => _goals.Count(goal => goal.IsDone);

    public string Progress => $"{Done} of {Total} done";

    public bool HideDone
    {
        get => _hideDone;
        set
        {
            _hideDone = value;
            Notify(nameof(HideDone));
        }
    }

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

    private SeasonTab BuildSeason(string title, Func<Goal, bool> belongs)
    {
        var categories = _goals
            .Where(belongs)
            .GroupBy(goal => goal.Item.Category)
            .OrderBy(group => group.Key)
            .Select(group => new CategoryTab(group.Key, BuildPlaces(group)))
            .ToList();
        return new SeasonTab(title, categories);
    }

    private static List<PlaceGroup> BuildPlaces(IEnumerable<Goal> goals) => goals
        .GroupBy(goal => goal.Need.Place)
        .OrderBy(group => group.Key != "Community Center")
        .ThenBy(group => group.Key, StringComparer.Ordinal)
        .Select(group => new PlaceGroup(group.Key, group
            .OrderBy(goal => goal.Need.Part, StringComparer.Ordinal)
            .ThenBy(goal => goal.Name, StringComparer.Ordinal)))
        .ToList();

    private void OnGoalChanged(Goal goal)
    {
        // Ids that aren't in this version's item list stay in the set, so they are never lost.
        if (goal.IsDone)
            _doneIds.Add(goal.Id);
        else
            _doneIds.Remove(goal.Id);

        Notify(nameof(Done));
        Notify(nameof(Progress));

        try
        {
            _store.Save(_doneIds);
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
