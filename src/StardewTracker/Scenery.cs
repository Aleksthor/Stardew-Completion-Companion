using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using StardewTracker.Core;

namespace StardewTracker;

/// <summary>
/// The picture behind each page: the farm made from the player's own game, or a painted scene when there is none.
/// The player can swap either for a picture of their own.
/// </summary>
public static class Scenery
{
    // Screenshots of a whole farm are huge, and no screen needs more than this.
    private const int MaxWidth = 2560;

    private static readonly string PicturesFolder = Path.Combine(AppFolder.Path, "scenery");
    private static readonly Dictionary<string, ImageSource> Loaded = [];

    /// <summary>Where the game puts the screenshots taken from its options menu.</summary>
    public static string GameScreenshots { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StardewValley", "Screenshots");

    public static ImageSource Get(string page)
    {
        if (Loaded.TryGetValue(page, out var scene))
            return scene;
        return Loaded[page] = ReadOwnPicture(page) ?? FarmPainter.Paint(page) ?? new BitmapImage(
            new Uri($"pack://application:,,,/Assets/Scenes/{Uri.EscapeDataString(page)}.png"));
    }

    /// <summary>Forgets every picture, so they are made again from a newly chosen game folder.</summary>
    public static void Reload() => Loaded.Clear();

    public static bool HasOwnPicture(string page) => File.Exists(OwnPicturePath(page));

    /// <summary>Copies a picture into the app's folder, so it stays when the original is moved or deleted.</summary>
    /// <exception cref="NotSupportedException">The file isn't a picture.</exception>
    public static void UseOwnPicture(string page, string file)
    {
        var picture = ReadPicture(file);
        Directory.CreateDirectory(PicturesFolder);
        if (!string.Equals(Path.GetFullPath(file), Path.GetFullPath(OwnPicturePath(page)), StringComparison.OrdinalIgnoreCase))
            File.Copy(file, OwnPicturePath(page), overwrite: true);
        Loaded[page] = picture;
    }

    public static void UsePaintedScene(string page)
    {
        File.Delete(OwnPicturePath(page));
        Loaded.Remove(page);
    }

    private static string OwnPicturePath(string page) => Path.Combine(PicturesFolder, page);

    private static ImageSource? ReadOwnPicture(string page)
    {
        try
        {
            return HasOwnPicture(page) ? ReadPicture(OwnPicturePath(page)) : null;
        }
        catch (Exception error) when (IsPictureError(error))
        {
            return null;
        }
    }

    /// <summary>Whether an error means that a picture couldn't be read or copied.</summary>
    public static bool IsPictureError(Exception error) => error is IOException or UnauthorizedAccessException
        or NotSupportedException or FileFormatException or ArgumentException or OverflowException
        or System.Runtime.InteropServices.COMException;

    private static BitmapImage ReadPicture(string file)
    {
        // Reading it from memory leaves the file free to be replaced later.
        var bytes = File.ReadAllBytes(file);
        var width = BitmapDecoder.Create(new MemoryStream(bytes), BitmapCreateOptions.DelayCreation,
            BitmapCacheOption.None).Frames[0].PixelWidth;

        var picture = new BitmapImage();
        picture.BeginInit();
        picture.CacheOption = BitmapCacheOption.OnLoad;
        picture.StreamSource = new MemoryStream(bytes);
        if (width > MaxWidth)
            picture.DecodePixelWidth = MaxWidth;
        picture.EndInit();
        picture.Freeze();
        return picture;
    }
}

/// <summary>Turns a page's title into the picture behind it, for use in XAML.</summary>
public sealed class SceneryConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string page ? Scenery.Get(page) : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Turns a page's title into the little picture on its tab, for use in XAML.</summary>
public sealed class TabIconConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string page
            ? new BitmapImage(new Uri($"pack://application:,,,/Assets/Tabs/{Uri.EscapeDataString(page)}.png"))
            : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
