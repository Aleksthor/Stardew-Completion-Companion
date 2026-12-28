using System.Text.Json.Serialization;

namespace StardewTracker.Core;

public enum Season { Spring, Summer, Fall, Winter }

/// <summary>
/// What kind of thing an item is, in the order the tabs are shown. The first three are tabs inside each season.
/// Festivals are both a tab there and a page. The rest are the same all year and have pages of their own.
/// </summary>
public enum Category { Fishing, Farming, Foraging, Mining, Artifacts, Animals, ArtisanGoods, FarmSupplies, Festivals, Rarecrows, Cooking }

/// <summary>Something you can get in the game. All of it comes from Data/items.json.</summary>
public sealed record GameItem
{
    public required string Name { get; init; }

    public required Category Category { get; init; }

    /// <summary>The seasons you can get it in. Empty means all year.</summary>
    public IReadOnlyList<Season> Seasons { get; init; } = [];

    /// <summary>Where to get it, such as "Mountain Lake" or "Keg: hops". For a dish, what it is cooked from.</summary>
    public string Where { get; init; } = "";

    /// <summary>The festival that has it, or null for everything you can get without one.</summary>
    public Festival? Festival { get; init; }

    /// <summary>The time of day a fish bites. Empty for everything else.</summary>
    public string Time { get; init; } = "";

    /// <summary>The weather a fish needs: "Sunny", "Rainy" or "Any". Empty for everything else.</summary>
    public string Weather { get; init; } = "";

    /// <summary>Which picture in the game's item sheet shows it, counted from the top left.</summary>
    public int? Sprite { get; init; }

    /// <summary>The same for things you place on the farm, such as scarecrows, which have a sheet of their own.</summary>
    public int? BigSprite { get; init; }

    /// <summary>
    /// For a dish, everything that goes into it and how much. A dish that takes another dish lists what that one is made of.
    /// </summary>
    public IReadOnlyDictionary<string, int> Uses { get; init; } = new Dictionary<string, int>();

    /// <summary>Every place that needs this item.</summary>
    public required IReadOnlyList<Need> Needs { get; init; }
}

/// <summary>One place an item is needed, such as a bundle in the Community Center.</summary>
public sealed record Need
{
    /// <summary>The heading it is listed under, such as "Community Center".</summary>
    [JsonPropertyName("for")]
    public required string Place { get; init; }

    /// <summary>The part of that place, such as "River Fish Bundle". Can be empty.</summary>
    public string Part { get; init; } = "";

    /// <summary>Anything else worth knowing, such as "gold quality". Can be empty.</summary>
    public string Note { get; init; } = "";

    /// <summary>How many of the item it takes.</summary>
    public int Count { get; init; } = 1;

    /// <summary>How many of the part's items are enough, such as any 5 of 9. Zero means all of them.</summary>
    public int Pick { get; init; }
}
