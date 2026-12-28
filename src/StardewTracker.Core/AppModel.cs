using System.Collections.ObjectModel;
using System.ComponentModel;

namespace StardewTracker.Core;

/// <summary>Everything the main window shows: the saved games, and the pages of the one that is open.</summary>
public sealed class AppModel : INotifyPropertyChanged
{
    private readonly IReadOnlyList<GameItem> _items;
    private readonly SaveLibrary _library;
    private bool _hideDone;
    private string _searchText = "";

    public AppModel(IReadOnlyList<GameItem> items, SaveLibrary library)
    {
        _items = items;
        _library = library;
        Tracker = new Tracker(items, library.Current);
        Tracker.PropertyChanged += OnTrackerChanged;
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
            Notify(nameof(IsHidingDone));
        }
    }

    /// <summary>What is typed in the search bar. While there is something, its results take the place of the page.</summary>
    public string SearchText
    {
        get => _searchText;
        set
        {
            if (_searchText == value)
                return;
            _searchText = value;
            CloseBundle();
            UpdateResults();
            Notify(nameof(SearchText));
        }
    }

    /// <summary>What the search found, or null when nothing is typed.</summary>
    public SearchResults? Results { get; private set; }

    /// <summary>What the main panel shows: the search results, or else the open page.</summary>
    public object Shown => Results ?? (object)Tracker.OpenPage;

    /// <summary>The bundle that is opened on top of the page or the search, or null.</summary>
    public BundleView? Bundle { get; private set; }

    /// <summary>A search and a bundle also show what is done, because it may be what you are looking for.</summary>
    public bool IsHidingDone => HideDone && Results is null && Bundle is null;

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

    /// <summary>Shows everything in a bundle, until it is closed or something else is opened.</summary>
    public void OpenBundle(PartGroup bundle) => ShowBundle(Tracker.ShowBundle(bundle.Place, bundle.Part));

    public void CloseBundle()
    {
        if (Bundle is not null)
            ShowBundle(null);
    }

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
        Tracker.PropertyChanged -= OnTrackerChanged;
        Tracker = tracker;
        Tracker.PropertyChanged += OnTrackerChanged;
        Notify(nameof(CurrentSave));
        Notify(nameof(Tracker));
        UpdateResults();
        if (Bundle is { } bundle)
            OpenBundle(bundle.Whole);
    }

    private void ShowBundle(BundleView? bundle)
    {
        Bundle?.Release();
        Bundle = bundle;
        Notify(nameof(Bundle));
        Notify(nameof(IsHidingDone));
    }

    private void UpdateResults()
    {
        Results?.Release();
        Results = string.IsNullOrWhiteSpace(SearchText) ? null : Tracker.Search(SearchText);
        Notify(nameof(Results));
        Notify(nameof(IsHidingDone));
        Notify(nameof(Shown));
    }

    private void OnTrackerChanged(object? sender, PropertyChangedEventArgs change)
    {
        if (change.PropertyName != nameof(Tracker.OpenPage))
            return;
        CloseBundle();
        Notify(nameof(Shown));
    }

    private void Notify(string property) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}
