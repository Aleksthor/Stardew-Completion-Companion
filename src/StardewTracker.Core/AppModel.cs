using System.Collections.ObjectModel;
using System.ComponentModel;

namespace StardewTracker.Core;

/// <summary>Everything the main window shows: the saved games, and the pages of the one that is open.</summary>
public sealed class AppModel : INotifyPropertyChanged
{
    private readonly IReadOnlyList<GameItem> _items;
    private readonly SaveLibrary _library;
    private bool _hideDone;

    public AppModel(IReadOnlyList<GameItem> items, SaveLibrary library)
    {
        _items = items;
        _library = library;
        Tracker = new Tracker(items, library.Current);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<SaveSlot> Saves => _library.Slots;

    public Tracker Tracker { get; private set; }

    public bool HideDone
    {
        get => _hideDone;
        set
        {
            _hideDone = value;
            Notify(nameof(HideDone));
        }
    }

    public SaveSlot CurrentSave
    {
        get => _library.Current;
        set
        {
            // The drop-down reports null for a moment while its list changes.
            if (value is null || value == _library.Current)
                return;
            _library.Select(value);
            ShowCurrentSave();
        }
    }

    public bool CanDeleteSave => Saves.Count > 1;

    /// <summary>Starts an empty saved game and opens it.</summary>
    public void AddSave(string name)
    {
        CurrentSave = _library.Add(name);
        Notify(nameof(CanDeleteSave));
    }

    public void DeleteCurrentSave()
    {
        _library.Delete(_library.Current);
        ShowCurrentSave();
        Notify(nameof(CanDeleteSave));
    }

    private void ShowCurrentSave()
    {
        var tracker = new Tracker(_items, _library.Current);
        tracker.OpenSameTabsAs(Tracker);
        Tracker = tracker;
        Notify(nameof(CurrentSave));
        Notify(nameof(Tracker));
    }

    private void Notify(string property) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}
