namespace StardewTracker.Core;

/// <summary>A festival or event that comes back every year, for items you can only get there.</summary>
public sealed record Festival
{
    public required string Name { get; init; }

    public required Season Season { get; init; }

    public required int Day { get; init; }

    /// <summary>The last day of an event that takes several. Zero when it is over in one.</summary>
    public int LastDay { get; init; }

    /// <summary>Its name with the date, such as "Night Market, Winter 15 to 17".</summary>
    public string Title => $"{Name}, {Date}";

    public string Date => LastDay > 0 ? $"{Season} {Day} to {LastDay}" : $"{Season} {Day}";
}
