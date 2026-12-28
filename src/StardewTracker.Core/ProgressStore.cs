using System.Text.Json;

namespace StardewTracker.Core;

/// <summary>Saves which goals are ticked off, as a list of goal ids in a JSON file.</summary>
public sealed class ProgressStore(string path)
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    /// <summary>The app's own folder in %AppData%.</summary>
    public static string Folder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StardewTracker");

    public static string DefaultPath => Path.Combine(Folder, "progress.json");

    public HashSet<string> Load()
    {
        if (!File.Exists(path))
            return [];

        try
        {
            return JsonSerializer.Deserialize<HashSet<string>>(File.ReadAllText(path)) ?? [];
        }
        catch (JsonException)
        {
            // Keep the unreadable file, so the next save doesn't wipe out what was in it.
            File.Copy(path, path + ".broken", overwrite: true);
            return [];
        }
    }

    public void Save(IEnumerable<string> doneIds)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // Write to a second file and swap it in, so a crash halfway can't leave a half-written save.
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(doneIds.Order(StringComparer.Ordinal), Options));
        File.Move(temporary, path, overwrite: true);
    }
}
