using System.Text.Json;
using System.Text.Json.Serialization;

namespace StardewTracker.Core;

/// <summary>Reads the list of items that is built into the app.</summary>
public static class ItemCatalog
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
    };

    public static IReadOnlyList<GameItem> Load()
    {
        using var stream = typeof(ItemCatalog).Assembly.GetManifestResourceStream("items.json")
            ?? throw new InvalidOperationException("items.json is missing from the build.");
        return JsonSerializer.Deserialize<List<GameItem>>(stream, Options) ?? [];
    }
}
