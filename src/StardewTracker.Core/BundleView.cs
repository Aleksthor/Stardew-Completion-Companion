namespace StardewTracker.Core;

/// <summary>
/// Everything one bundle or collection takes, whichever pages its items are on. The boxes are the same goals the pages show,
/// so ticking one here ticks it there.
/// </summary>
public sealed class BundleView
{
    internal BundleView(PartGroup whole, IReadOnlyList<PartGroup> spots)
    {
        Whole = whole;
        Spots = spots;
        Rule = whole.Goals[0].Need is { Pick: > 0 } need ? $"takes any {need.Pick} of these {whole.Total}"
            : whole.Total == 1 ? "takes only this" : $"takes all {whole.Total}";
    }

    public PartGroup Whole { get; }

    /// <summary>The items by when you can get them, such as Fishing with "Spring, Fall" next to it.</summary>
    public IReadOnlyList<PartGroup> Spots { get; }

    /// <summary>How many of the items are enough.</summary>
    public string Rule { get; }

    /// <summary>Stops listening to the goals, which outlive this view.</summary>
    internal void Release()
    {
        Whole.Release();
        foreach (var spot in Spots)
            spot.Release();
    }
}
