namespace StardewTracker.Core;

/// <summary>What a tag is about. Each kind has its own color, named after it in Theme.xaml.</summary>
public enum TagKind
{
    Spring, Summer, Fall, Winter, EverySeason,
    Sunny, Rainy, AnyWeather,
    Ocean, River, Lake, Forest, Valley, Mines, Desert, Island, Swamp, Farm, Town, Festival,
    Machine, Geode,
}

/// <summary>A short colored label, such as "Ocean" or "Winter 8".</summary>
public sealed record Tag(string Text, TagKind Kind)
{
    /// <summary>One tag for each season, or a single one for all of them.</summary>
    internal static IReadOnlyList<Tag> ForSeasons(GameItem item) => item.Seasons.Count == 0
        ? [new Tag("Every season", TagKind.EverySeason)]
        : [.. item.Seasons.Select(season => new Tag(season.ToString(), KindOf(season)))];

    internal static Tag ForDate(Festival festival) => new(festival.Date, KindOf(festival.Season));

    internal static Tag? ForWeather(string weather) => weather switch
    {
        "" => null,
        "Sunny" => new Tag(weather, TagKind.Sunny),
        "Rainy" => new Tag(weather, TagKind.Rainy),
        _ => new Tag("Any weather", TagKind.AnyWeather),
    };

    private static TagKind KindOf(Season season) => season switch
    {
        Season.Spring => TagKind.Spring,
        Season.Summer => TagKind.Summer,
        Season.Fall => TagKind.Fall,
        _ => TagKind.Winter,
    };
}
