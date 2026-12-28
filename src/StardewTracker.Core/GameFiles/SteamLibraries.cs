using System.Text.RegularExpressions;

namespace StardewTracker.Core.GameFiles;

/// <summary>Reads Steam's libraryfolders.vdf, which lists every drive Steam installs games on.</summary>
public static partial class SteamLibraries
{
    public static IEnumerable<string> ReadPaths(string libraryFolders) =>
        PathLine().Matches(libraryFolders).Select(match => match.Groups[1].Value.Replace(@"\\", @"\"));

    [GeneratedRegex("\"path\"\\s+\"([^\"]+)\"")]
    private static partial Regex PathLine();
}
