using System.ComponentModel;

namespace StardewTracker.Core;

/// <summary>
/// One box on a checklist: an item and one place that needs it. An item in several seasons
/// has a single Goal that every season shares, so changing it in one changes it in all.
/// </summary>
public sealed class Goal : INotifyPropertyChanged
{
    /// <summary>How many lines fit in a box below the name.</summary>
    private const int Lines = 3;

    private int _collected;
    private int _used;
    private bool _isCovered;

    public Goal(GameItem item, Need need)
    {
        Item = item;
        Need = need;
        Id = $"{item.Name}|{need.Place}|{need.Part}";
        Weather = Tag.ForWeather(item.Weather);
        // A dish has its ingredients there instead of a place.
        (Places, Detail) = item.Category == Category.Cooking ? ([], item.Where) : PlaceTags.Read(item.Where);

        var free = Lines - (Weather is null ? 0 : 1) - (IsCounted ? 1 : 0) - (HasRoomForNote ? 1 : 0);
        PlaceLines = Places.Count == 0 ? 0 : Detail.Length > 0 ? 1 : Math.Min(free, 2);
        DetailLines = Detail.Length == 0 ? 0 : Math.Min(free - PlaceLines, 2);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The player changed how many they have.</summary>
    internal event Action? Edited;

    public GameItem Item { get; }

    public Need Need { get; }

    /// <summary>What the save file stores. Changing a name, place or part in items.json loses its progress.</summary>
    public string Id { get; }

    public string Name => Item.Name;

    /// <summary>The bundle and anything special about it, such as "Quality Crops Bundle: gold quality".</summary>
    public string Requirement =>
        string.Join(": ", new[] { Need.Part, Need.Note }.Where(text => text.Length > 0));

    /// <summary>Everything about it in full, for when the box is too small to show it all.</summary>
    public string Details => string.Join("\n", new[] { Name, Item.Where, Item.Time, Requirement,
            Used > 0 ? $"{Used} went into dishes you have made" : "" }
        .Where(text => text.Length > 0));

    /// <summary>True when it takes more than one, so the box needs a counter.</summary>
    public bool IsCounted => Need.Count > 1;

    /// <summary>Where to get it, as tags.</summary>
    public IReadOnlyList<Tag> Places { get; }

    /// <summary>What else there is to say about where to get it, such as "near the log".</summary>
    public string Detail { get; }

    /// <summary>The weather a fish needs, or null.</summary>
    public Tag? Weather { get; }

    /// <summary>How many lines the box has for the places, so that everything fits.</summary>
    public int PlaceLines { get; }

    /// <summary>How many lines the box has for the detail. Zero when there is none, or no room for it.</summary>
    public int DetailLines { get; }

    /// <summary>False for a fish with a counter, because its weather takes the note's place.</summary>
    public bool HasRoomForNote => Need.Note.Length > 0 && !(IsCounted && Item.Weather.Length > 0);

    /// <summary>
    /// How many you have, from zero to what it takes. What went into dishes you have made always counts,
    /// so it can't go below that.
    /// </summary>
    public int Have
    {
        get => Math.Max(_collected, _used);
        set
        {
            value = Math.Clamp(value, _used, Need.Count);
            if (value != Have)
                Collected = value;
        }
    }

    /// <summary>How many the player has counted. This is what the save file stores.</summary>
    internal int Collected
    {
        get => _collected;
        set
        {
            _collected = Math.Clamp(value, 0, Need.Count);
            NotifyHave();
            Edited?.Invoke();
        }
    }

    /// <summary>For an ingredient, how many went into the dishes that are made.</summary>
    internal int Used
    {
        get => _used;
        set
        {
            if (_used == value)
                return;
            _used = value;
            NotifyHave();
        }
    }

    public string CountText => $"{Have} / {Need.Count}";

    /// <summary>Setting it goes straight to all of them or none.</summary>
    public bool IsDone
    {
        get => Have == Need.Count;
        set => Collected = value ? Need.Count : 0;
    }

    /// <summary>True when its bundle takes any few items and already has enough others.</summary>
    public bool IsCovered
    {
        get => _isCovered;
        internal set
        {
            if (_isCovered == value)
                return;
            _isCovered = value;
            Notify(nameof(IsCovered));
            Notify(nameof(IsSettled));
        }
    }

    /// <summary>Nothing left to do here: done, or its bundle doesn't need it any more.</summary>
    public bool IsSettled => IsDone || IsCovered;

    private void NotifyHave()
    {
        Notify(nameof(Have));
        Notify(nameof(CountText));
        Notify(nameof(IsDone));
        Notify(nameof(IsSettled));
        Notify(nameof(Details));
    }

    private void Notify(string property) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}
