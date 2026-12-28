using System.ComponentModel;

namespace StardewTracker.Core;

/// <summary>
/// One line on a checklist: an item and one place that needs it. An item in several seasons
/// has a single Goal that every season tab shares, so ticking it in one ticks it in all.
/// </summary>
public sealed class Goal(GameItem item, Need need, bool isDone) : INotifyPropertyChanged
{
    private bool _isDone = isDone;

    public event PropertyChangedEventHandler? PropertyChanged;

    public GameItem Item { get; } = item;

    public Need Need { get; } = need;

    /// <summary>What the save file stores. Changing a name or part in items.json loses its tick.</summary>
    public string Id { get; } = $"{item.Name}|{need.Place}|{need.Part}";

    public string Name => Item.Name;

    /// <summary>The bundle and amount, such as "Quality Crops Bundle: 5 gold quality".</summary>
    public string Requirement =>
        string.Join(": ", new[] { Need.Part, Need.Note }.Where(text => text.Length > 0));

    public string How => Item.How;

    public bool IsDone
    {
        get => _isDone;
        set
        {
            if (_isDone == value)
                return;
            _isDone = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsDone)));
        }
    }
}
