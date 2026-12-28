namespace StardewTracker.Core;

/// <summary>The app's own folder in %AppData%.</summary>
public static class AppFolder
{
    public static string Path { get; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StardewTracker");
}
