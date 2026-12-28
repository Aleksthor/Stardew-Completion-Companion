using System.Text.RegularExpressions;

namespace StardewTracker.Core;

/// <summary>Finds the places in a text such as "Mountain Lake, near the log", so they can be shown as tags.</summary>
internal static partial class PlaceTags
{
    private static readonly Dictionary<string, Tag> Known = Build(
        (TagKind.Ocean, ["Ocean", "Beach", "The beach", "Crab pot in saltwater"]),
        (TagKind.River, ["River", "Rivers", "Town River", "Forest River", "Waterfalls", "Crab pot in freshwater"]),
        (TagKind.Lake, ["Mountain Lake", "Forest Pond", "Forest Farm Pond", "Lakes and ponds"]),
        (TagKind.Forest, ["Forest", "Secret Woods", "Cindersap Forest"]),
        (TagKind.Valley, ["Around the valley", "Mountain", "Backwoods", "Railroad"]),
        (TagKind.Mines, ["The Mines", "Skull Cavern"]),
        (TagKind.Desert, ["Desert", "The Desert"]),
        (TagKind.Island, ["Ginger Island", "Pirate Cove"]),
        (TagKind.Swamp, ["The Sewers", "Sewers", "Mutant Bug Lair", "Witch's Swamp"]),
        (TagKind.Farm, ["Farm", "Barn", "Coop", "Fish pond", "Wilderness Farm", "Forest Farm", "Beach Farm"]),
        (TagKind.Town, ["Town", "Bus Stop", "Pierre's shop", "Museum", "Community Center"]),
        (TagKind.Festival, ["Submarine at Night Market"]),
        (TagKind.Machine, ["Bee House", "Cheese Press", "Crab pot", "Dehydrator", "Fish Smoker", "Furnace", "Keg", "Lightning Rod",
            "Loom", "Mayonnaise Machine", "Oil Maker", "Preserves Jar", "Tapper"]),
        (TagKind.Geode, ["Geode", "Frozen Geode", "Magma Geode", "Omni Geode"]));

    /// <summary>Texts that start with a place but only make sense as a whole, so the text stays next to the tag.</summary>
    private static readonly (string Start, Tag Tag)[] Phrases =
    [
        ("Casino in the desert", new Tag("Desert", TagKind.Desert)),
        ("Dwarf in the Mines", Known["The Mines"]),
        ("Hoeing in Mines", Known["The Mines"]),
        ("Around the valley in ", Known["Around the valley"]),
        ("Secret Woods in ", Known["Secret Woods"]),
    ];

    /// <summary>The places a text starts with, and what it says after them.</summary>
    public static (IReadOnlyList<Tag> Places, string Detail) Read(string where)
    {
        if (ArtifactSpots().Match(where) is { Success: true } spots)
            return (ReadPlaces(spots.Groups["places"].Value).Places, "Artifact spots" + spots.Groups["rest"].Value);

        foreach (var (start, tag) in Phrases)
        {
            if (where.StartsWith(start, StringComparison.Ordinal))
                return ([tag], where);
        }

        return ReadPlaces(where);
    }

    private static (IReadOnlyList<Tag> Places, string Detail) ReadPlaces(string text)
    {
        List<Tag> places = [];
        var end = 0;
        foreach (Match piece in Pieces().Matches(text))
        {
            var name = piece.Groups["name"].Value;
            if (name.StartsWith("Ginger Island ", StringComparison.Ordinal))
                name = "Ginger Island";
            if (!Known.TryGetValue(name, out var tag))
                break;
            places.Add(tag);
            end = piece.Groups["name"].Index + piece.Groups["name"].Length;
            if (piece.Groups["last"].Success)
                break;
        }
        return (places, text[end..].TrimStart(',', ':', ' '));
    }

    private static Dictionary<string, Tag> Build(params (TagKind Kind, string[] Names)[] kinds) => kinds
        .SelectMany(kind => kind.Names.Select(name => new Tag(name, kind.Kind)))
        .ToDictionary(tag => tag.Text, StringComparer.OrdinalIgnoreCase);

    /// <summary>"Artifact spots (Beach, Forest), Bone Nodes".</summary>
    [GeneratedRegex(@"^Artifact spots \((?<places>[^)]+)\)(?<rest>.*)$")]
    private static partial Regex ArtifactSpots();

    /// <summary>
    /// The names between commas or an "or". What follows a colon or an opening bracket is about the last place,
    /// except for the bracket in "Ginger Island North &amp; West (freshwater)".
    /// </summary>
    [GeneratedRegex(@"\G(?:, or |, | or )?(?<name>Ginger Island[^,:]*|.+?)(?:(?<last>: | \()|(?=, | or |$))")]
    private static partial Regex Pieces();
}
