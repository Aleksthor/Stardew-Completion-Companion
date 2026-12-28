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
        {
            goal.PropertyChanged += (_, change) =>
            {
                if (change.PropertyName == nameof(Goal.IsSettled))
                    Notify(nameof(Progress));
            };
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Title { get; }

    public IReadOnlyList<Goal> Goals { get; }

    public int Total => Goals.Count;

    public int Done => Goals.Count(goal => goal.IsSettled);

    public string Progress => $"{Done} / {Total}";

    protected void Notify(string property) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}

/// <summary>The goals for one place, such as the Community Center.</summary>
public sealed class PlaceGroup(string place, IEnumerable<Goal> goals) : Checklist(place, goals);

/// <summary>A checklist with a tab button. Clicking the button opens it.</summary>
public abstract class TabChecklist(string title, IEnumerable<Goal> goals) : Checklist(title, goals)
{
    private bool _isOpen;

    internal event Action? Opened;

    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            // A tab closes only when another one opens, never by itself.
            if (value && !_isOpen)
                Opened?.Invoke();
        }
    }

    internal void Show(bool isOpen)
    {
        if (_isOpen == isOpen)
            return;
        _isOpen = isOpen;
        Notify(nameof(IsOpen));
    }
}

/// <summary>A tab such as Fishing, split by where its items are needed.</summary>
public sealed class CategoryTab(Category category, IReadOnlyList<PlaceGroup> places)
    : TabChecklist(category.ToString(), places.SelectMany(place => place.Goals))
{
    public Category Category { get; } = category;

    public IReadOnlyList<PlaceGroup> Places { get; } = places;
}

/// <summary>One of the tabs at the top: a season, everything that isn't tied to one, mining or artifacts.</summary>
public sealed class Page(string title, IReadOnlyList<CategoryTab> categories)
    : TabChecklist(title, categories.SelectMany(category => category.Goals))
{
    public IReadOnlyList<CategoryTab> Categories { get; } = categories;

    /// <summary>A page with a single category doesn't need a row of tabs for it.</summary>
    public bool HasTabs => Categories.Count > 1;

    public CategoryTab? OpenCategory { get; private set; }

    /// <summary>Opens a category, or the first one when this page doesn't have it.</summary>
    internal void ShowCategory(Category category)
    {
        OpenCategory = Categories.FirstOrDefault(tab => tab.Category == category) ?? Categories.FirstOrDefault();
        foreach (var tab in Categories)
            tab.Show(tab == OpenCategory);
        Notify(nameof(OpenCategory));
    }
}
