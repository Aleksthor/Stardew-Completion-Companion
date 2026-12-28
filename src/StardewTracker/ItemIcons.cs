using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using StardewTracker.Core;
using StardewTracker.Core.GameFiles;

namespace StardewTracker;

/// <summary>
/// Gets item icons from the player's own copy of the game, so the app doesn't have to include the game's art.
/// </summary>
public static class ItemIcons
{
    private const int IconSize = 16;
    private const int BigIconHeight = 32;

    private static readonly string SheetPath = Path.Combine("Content", "Maps", "springobjects.xnb");
    private static readonly string BigSheetPath = Path.Combine("Content", "TileSheets", "Craftables.xnb");
    private static readonly string SavedFolderPath = Path.Combine(AppFolder.Path, "game-folder.txt");
    private static readonly Dictionary<int, ImageSource> Icons = [];
    private static readonly Dictionary<int, ImageSource> BigIcons = [];
    private static BitmapSource? _sheet;
    private static BitmapSource? _bigSheet;

    public static bool AreLoaded => _sheet is not null;

    /// <summary>Where the game was found, or null when it wasn't.</summary>
    public static string? GameFolder { get; private set; }

    /// <summary>Looks for the game where it is usually installed.</summary>
    public static void FindGame()
    {
        foreach (var folder in PossibleFolders())
        {
            if (TryLoad(folder))
                return;
        }
    }

    /// <summary>Uses the game in a folder the player picked, and remembers it.</summary>
    public static bool UseFolder(string folder)
    {
        if (!TryLoad(folder))
            return false;

        try
        {
            Directory.CreateDirectory(AppFolder.Path);
            File.WriteAllText(SavedFolderPath, folder);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // The icons work now, they just have to be picked again next time.
        }

        return true;
    }

    public static ImageSource? Get(GameItem item) =>
        item.Sprite is { } sprite ? Cut(_sheet, Icons, sprite, IconSize)
        : item.BigSprite is { } bigSprite ? Cut(_bigSheet, BigIcons, bigSprite, BigIconHeight)
        : null;

    private static ImageSource? Cut(BitmapSource? sheet, Dictionary<int, ImageSource> icons, int sprite, int height)
    {
        if (sheet is null)
            return null;
        if (icons.TryGetValue(sprite, out var icon))
            return icon;

        var perRow = sheet.PixelWidth / IconSize;
        var area = new Int32Rect(sprite % perRow * IconSize, sprite / perRow * height, IconSize, height);
        if (area.Y + height > sheet.PixelHeight)
            return null;

        icon = new CroppedBitmap(sheet, area);
        icon.Freeze();
        return icons[sprite] = icon;
    }

    /// <summary>Reads one of the game's pictures. Throws when it is missing or can't be read.</summary>
    internal static BitmapSource ReadSheet(string path)
    {
        var texture = GameTexture.Read(File.ReadAllBytes(path));

        // The game stores red first and Windows wants blue first.
        var pixels = texture.Pixels;
        for (var i = 0; i < pixels.Length; i += 4)
            (pixels[i], pixels[i + 2]) = (pixels[i + 2], pixels[i]);

        var sheet = BitmapSource.Create(texture.Width, texture.Height, 96, 96, PixelFormats.Pbgra32,
            null, pixels, texture.Width * 4);
        sheet.Freeze();
        return sheet;
    }

    private static bool TryLoad(string folder)
    {
        try
        {
            var path = Path.Combine(folder, SheetPath);
            if (!File.Exists(path))
                return false;

            var sheet = ReadSheet(path);
            if (sheet.PixelWidth < IconSize)
                return false;

            GameFolder = folder;
            _sheet = sheet;
            Icons.Clear();
            BigIcons.Clear();
            _bigSheet = TryReadBigSheet(folder);
            return true;
        }
        catch (Exception error) when (error is IOException or InvalidDataException
            or UnauthorizedAccessException or ArgumentException)
        {
            return false;
        }
    }

    /// <summary>Only a few items need it, so the other icons still show when it can't be read.</summary>
    private static BitmapSource? TryReadBigSheet(string folder)
    {
        try
        {
            var sheet = ReadSheet(Path.Combine(folder, BigSheetPath));
            return sheet.PixelWidth < IconSize ? null : sheet;
        }
        catch (Exception error) when (error is IOException or InvalidDataException
            or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }

    private static List<string> PossibleFolders()
    {
        const string game = "Stardew Valley";
        var folders = new List<string>();
        try
        {
            if (File.Exists(SavedFolderPath))
                folders.Add(File.ReadAllText(SavedFolderPath).Trim());

            if (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) is string steam)
            {
                folders.Add(Path.Combine(steam, "steamapps", "common", game));
                var libraries = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
                if (File.Exists(libraries))
                {
                    folders.AddRange(SteamLibraries.ReadPaths(File.ReadAllText(libraries))
                        .Select(library => Path.Combine(library, "steamapps", "common", game)));
                }
            }

            const string gog = @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\GOG.com\Games\1453375253";
            if (Registry.GetValue(gog, "path", null) is string gogFolder)
                folders.Add(gogFolder);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException
            or System.Security.SecurityException or ArgumentException)
        {
            // Whatever was found so far is still worth trying.
        }

        return folders;
    }
}

/// <summary>Turns an item into its icon, for use in XAML.</summary>
public sealed class ItemIconConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is GameItem item ? ItemIcons.Get(item) : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
