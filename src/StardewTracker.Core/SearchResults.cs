namespace StardewTracker.Core;

/// <summary>
/// The boxes that match what was typed in the search bar, from every page. They are the same goals the pages show,
/// so ticking one here ticks it there.
/// </summary>
public sealed class SearchResults
{
    /// <summary>Showing hundreds of boxes after a single letter would only make typing slow.</summary>
    public const int Most = 60;

    internal SearchResults(string text, int found, IReadOnlyList<PlaceGroup> groups)
    {
        Groups = groups;
        Summary = found switch
        {
            0 => $"Nothing found for \"{text}\"",
            1 => "1 match",
            > Most => $"The first {Most} of {found} matches",
            _ => $"{found} matches",
        };
    }

    public string Summary { get; }

    /// <summary>One group for each spot in the menu, such as Fishing with the seasons as tags, split by what needs the item.</summary>
    public IReadOnlyList<PlaceGroup> Groups { get; }

    /// <summary>Stops listening to the goals, which outlive every search.</summary>
    internal void Release()
    {
        foreach (var group in Groups)
            group.Release();
    }
}
