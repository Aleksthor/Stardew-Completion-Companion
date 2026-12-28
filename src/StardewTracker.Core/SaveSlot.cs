using System.ComponentModel;
using System.Text.Json;

namespace StardewTracker.Core;

/// <summary>One saved game: a name and how many of everything you have, in a JSON file of its own.</summary>
public sealed class SaveSlot : INotifyPropertyChanged
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private SaveSlot(string path, string name, Dictionary<string, int> counts)
    {
        Path = path;
        Name = name;
        Counts = counts;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Name { get; private set; }

    /// <summary>How many you have for each goal id. Goals you have none of are left out.</summary>
    public Dictionary<string, int> Counts { get; }

    internal string Path { get; }

    internal static SaveSlot Create(string path, string name, Dictionary<string, int> counts)
    {
        var slot = new SaveSlot(path, name, counts);
        slot.Write();
        return slot;
    }

    /// <summary>Opens a saved game, or returns null when the file can't be read. The file is left alone then.</summary>
    internal static SaveSlot? Open(string path)
    {
        try
        {
            var data = JsonSerializer.Deserialize<Data>(File.ReadAllText(path), Options);
            return data is { Name: not null, Counts: not null } ? new SaveSlot(path, data.Name, data.Counts) : null;
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>What screen readers say for it in the drop-down.</summary>
    public override string ToString() => Name;

    public void Rename(string name)
    {
        var old = Name;
        Name = name;
        try
        {
            Write();
        }
        catch
        {
            Name = old;
            throw;
        }

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
    }

    public void Write()
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);

        // Write to a second file and swap it in, so a crash halfway can't leave a half-written save.
        var temporary = Path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(new Data(Name, Counts), Options));
        File.Move(temporary, Path, overwrite: true);
    }

    private sealed record Data(string Name, Dictionary<string, int> Counts);
}
