using System.Collections.ObjectModel;
using System.Text.Json;

namespace StardewTracker.Core;

/// <summary>All the saved games in a folder. There is always at least one.</summary>
public sealed class SaveLibrary
{
    private const string FirstName = "Save 1";

    private readonly string _folder;
    private readonly string _currentPath;

    public SaveLibrary(string appFolder)
    {
        _folder = Path.Combine(appFolder, "saves");
        _currentPath = Path.Combine(appFolder, "current-save.txt");
        Directory.CreateDirectory(_folder);

        Slots = new ObservableCollection<SaveSlot>(Directory.GetFiles(_folder, "*.json")
            .Select(SaveSlot.Open).OfType<SaveSlot>().OrderBy(slot => slot.Name, StringComparer.CurrentCultureIgnoreCase));

        if (Slots.Count == 0)
            Slots.Add(SaveSlot.Create(NewPath(), FirstName, ReadFirstVersion(Path.Combine(appFolder, "progress.json"))));

        var current = File.Exists(_currentPath) ? File.ReadAllText(_currentPath).Trim() : "";
        Current = Slots.FirstOrDefault(slot => Path.GetFileName(slot.Path) == current) ?? Slots[0];
    }

    public ObservableCollection<SaveSlot> Slots { get; }

    /// <summary>The saved game that is open, which is also the one that opens next time.</summary>
    public SaveSlot Current { get; private set; }

    public void Select(SaveSlot slot)
    {
        Current = slot;
        File.WriteAllText(_currentPath, Path.GetFileName(slot.Path));
    }

    public SaveSlot Add(string name)
    {
        var slot = SaveSlot.Create(NewPath(), name, []);
        Slots.Add(slot);
        return slot;
    }

    /// <summary>Takes a saved game off the list. Its file moves to a "deleted" folder, so it can be brought back.</summary>
    public void Delete(SaveSlot slot)
    {
        if (Slots.Count == 1)
            throw new InvalidOperationException("The last saved game can't be deleted.");

        var deleted = Path.Combine(_folder, "deleted");
        Directory.CreateDirectory(deleted);
        File.Move(slot.Path, Path.Combine(deleted, Path.GetFileName(slot.Path)), overwrite: true);
        Slots.Remove(slot);
        if (slot == Current)
            Select(Slots[0]);
    }

    private string NewPath() => Path.Combine(_folder, $"{Guid.NewGuid():N}.json");

    /// <summary>The first version of the app had a single save, with only a list of what was done.</summary>
    private static Dictionary<string, int> ReadFirstVersion(string path)
    {
        if (!File.Exists(path))
            return [];

        try
        {
            // The tracker lowers "as many as possible" to what each goal needs.
            return (JsonSerializer.Deserialize<HashSet<string>>(File.ReadAllText(path)) ?? [])
                .ToDictionary(id => id.Replace("|Abandoned JojaMart|", "|Movie Theater|"), _ => int.MaxValue);
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
