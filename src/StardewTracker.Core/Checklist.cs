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
            goal.PropertyChanged += OnGoalChanged;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Title { get; }

    public IReadOnlyList<Goal> Goals { get; }

    /// <summary>Colored labels next to the title, such as the seasons.</summary>
    public IReadOnlyList<Tag> Tags { get; init; } = [];

    public int Total => Goals.Count;

    public int Done => Goals.Count(goal => goal.IsSettled);

    public string Progress => $"{Done} / {Total}";

    /// <summary>Nothing left to do in this list.</summary>
    public bool IsSettled => Done == Total;

    /// <summary>Stops listening to the goals. Only needed for a list that goes away before they do.</summary>
    internal virtual void Release()
    {
        foreach (var goal in Goals)
            goal.PropertyChanged -= OnGoalChanged;
    }

    protected void Notify(string property) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));

    private void OnGoalChanged(object? sender, PropertyChangedEventArgs change)
    {
        if (change.PropertyName != nameof(Goal.IsSettled))
            return;
        Notify(nameof(Progress));
        Notify(nameof(IsSettled));
    }
}

/// <summary>The goals on one tab for one place, such as the Community Center, split by bundle.</summary>
public sealed class PlaceGroup(string place, IReadOnlyList<PartGroup> parts)
    : Checklist(place, parts.SelectMany(part => part.Goals))
{
    public IReadOnlyList<PartGroup> Parts { get; } = parts;

    /// <summary>
    /// What a click on "see all" opens, for a place that isn't split up and has more on other pages. Otherwise null,
    /// because the headings of the parts can be clicked instead.
    /// </summary>
    public PartGroup? More { get; } = parts is [{ HasTitle: false } only] && only.WholeCount > only.Total ? only : null;

    internal override void Release()
    {
        base.Release();
        foreach (var part in Parts)
            part.Release();
    }
}

/// <summary>
/// The goals on one tab for one part of a place, such as a bundle. The rest of the bundle can be on other tabs,
/// so it also knows how far along the whole bundle is.
/// </summary>
public sealed class PartGroup : Checklist
{
    private readonly IReadOnlyList<Goal> _whole;
    private readonly int _needed;
    private readonly string? _caption;

    /// <param name="caption">Shown next to the title instead of the progress.</param>
    public PartGroup(string title, IEnumerable<Goal> goals, IEnumerable<Goal> whole, string? caption = null) : base(title, goals)
    {
        _caption = caption;
        _whole = whole.ToList();
        _needed = _whole[0].Need.Pick > 0 ? _whole[0].Need.Pick : _whole.Count;
        foreach (var goal in _whole)
            goal.PropertyChanged += OnWholeChanged;
    }

    /// <summary>False for places that aren't split up, which then need no heading.</summary>
    public bool HasTitle => Title.Length > 0;

    /// <summary>The place it is a part of, such as the Community Center.</summary>
    public string Place => _whole[0].Need.Place;

    /// <summary>Its name within that place, such as "River Fish Bundle". Empty when the place isn't split up.</summary>
    public string Part => _whole[0].Need.Part;

    /// <summary>Whether clicking its heading shows the whole bundle.</summary>
    public bool CanOpen { get; init; }

    /// <summary>How many boxes it has on all pages together.</summary>
    public int WholeCount => _whole.Count;

    /// <summary>True when the whole bundle is done, on every tab.</summary>
    public bool IsComplete => WholeDone == _needed;

    public string WholeProgress => $"{WholeDone} / {_needed} in total";

    /// <summary>The small text after the title.</summary>
    public string Caption => _caption ?? WholeProgress;

    private int WholeDone => Math.Min(_whole.Count(goal => goal.IsDone), _needed);

    internal override void Release()
    {
        base.Release();
        foreach (var goal in _whole)
            goal.PropertyChanged -= OnWholeChanged;
    }

    private void OnWholeChanged(object? sender, PropertyChangedEventArgs change)
    {
        if (change.PropertyName != nameof(Goal.IsDone))
            return;
        Notify(nameof(WholeProgress));
        Notify(nameof(Caption));
        Notify(nameof(IsComplete));
    }
}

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

/// <summary>
/// One half of a season's tab: what won't be there in every season, or what always is.
/// On the other pages everything is in one section without a title.
/// </summary>
public sealed class Section(string title, IReadOnlyList<PlaceGroup> places)
    : Checklist(title, places.SelectMany(place => place.Goals))
{
    public bool HasTitle => Title.Length > 0;

    public IReadOnlyList<PlaceGroup> Places { get; } = places;
}

/// <summary>A tab such as Fishing, split by season or not, and then by where its items are needed.</summary>
public sealed class CategoryTab(Category category, IReadOnlyList<Section> sections)
    : TabChecklist(TitleOf(category), sections.SelectMany(section => section.Goals))
{
    public Category Category { get; } = category;

    public IReadOnlyList<Section> Sections { get; } = sections;

    internal static string TitleOf(Category category) => category switch
    {
        Category.ArtisanGoods => "Artisan goods",
        Category.FarmSupplies => "Farm supplies",
        _ => category.ToString(),
    };
}

/// <summary>One of the sections in the menu: a season, or a category that is the same all year, such as Mining.</summary>
public sealed class Page(string title, IReadOnlyList<CategoryTab> categories)
    : TabChecklist(title, categories.SelectMany(category => category.Goals))
{
    public IReadOnlyList<CategoryTab> Categories { get; } = categories;

    /// <summary>A page with a single category doesn't need a row of tabs for it.</summary>
    public bool HasTabs => Categories.Count > 1;

    public CategoryTab? OpenCategory { get; private set; }

    /// <summary>Opens a category. When this page doesn't have it, the page keeps the one it had open.</summary>
    internal void ShowCategory(Category category)
    {
        OpenCategory = Categories.FirstOrDefault(tab => tab.Category == category)
            ?? OpenCategory ?? Categories.FirstOrDefault();
        foreach (var tab in Categories)
            tab.Show(tab == OpenCategory);
        Notify(nameof(OpenCategory));
    }
}

/// <summary>A heading in the menu with the pages under it.</summary>
public sealed record PageGroup(string Title, IReadOnlyList<Page> Pages);
