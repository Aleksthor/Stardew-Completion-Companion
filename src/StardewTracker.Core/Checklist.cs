using System.ComponentModel;

namespace StardewTracker.Core;

/// <summary>A titled set of goals that counts how many are done.</summary>
public abstract class Checklist : INotifyPropertyChanged
{
    protected Checklist(string title, IEnumerable<Goal> goals)
    {
        Title = title;
        Goals = goals.Distinct().ToList();
        foreach (var goal in Goals)
            goal.PropertyChanged += (_, _) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Title { get; }

    public IReadOnlyList<Goal> Goals { get; }

    public int Total => Goals.Count;

    public int Done => Goals.Count(goal => goal.IsSettled);

    public bool IsComplete => Done == Total;

    public string Progress => $"{Done} / {Total}";
}

/// <summary>The goals for one place, such as the Community Center.</summary>
public sealed class PlaceGroup(string place, IEnumerable<Goal> goals) : Checklist(place, goals);

/// <summary>A tab such as Fishing, split by where its items are needed.</summary>
public sealed class CategoryTab(Category category, IReadOnlyList<PlaceGroup> places)
    : Checklist(category.ToString(), places.SelectMany(place => place.Goals))
{
    public IReadOnlyList<PlaceGroup> Places { get; } = places;
}

/// <summary>A tab for a season, or for everything that isn't tied to one.</summary>
public sealed class SeasonTab(string title, IReadOnlyList<CategoryTab> categories)
    : Checklist(title, categories.SelectMany(category => category.Goals))
{
    public IReadOnlyList<CategoryTab> Categories { get; } = categories;
}
