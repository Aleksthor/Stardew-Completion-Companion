using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using StardewTracker.Core.GameFiles;

namespace StardewTracker;

/// <summary>The pictures of one Junimo: the frames for standing still, and for walking to the right.</summary>
public sealed record JunimoLook(ImageSource[] Standing, ImageSource[] Walking)
{
    public const int Size = 16;

    // Where the frames are in the game's Junimo picture, counted from the top left.
    private const int GameStanding = 8;
    private const int GameStandingCount = 4;
    private const int GameWalking = 16;
    private const int GameWalkingCount = 8;

    private static readonly string GameSheetPath = Path.Combine("Content", "Characters", "Junimo.xnb");

    // The game has one pale Junimo and colors it in, so this does too.
    private static readonly Color[] GameColors =
    [
        Color.FromRgb(0xFF, 0x9C, 0xC4), Color.FromRgb(0xFF, 0xD2, 0x5E), Color.FromRgb(0xC3, 0xA2, 0xFF),
        Color.FromRgb(0x86, 0xD0, 0xFF), Color.FromRgb(0xA6, 0xE0, 0x5C), Color.FromRgb(0xFF, 0xA0, 0x78),
    ];

    /// <summary>The game's Junimos in every color, or the app's own little sprouts when the game isn't found.</summary>
    public static IReadOnlyList<JunimoLook> LoadAll() => LoadFromGame() ?? LoadSprouts();

    private static List<JunimoLook>? LoadFromGame()
    {
        if (ItemIcons.GameFolder is not { } folder)
            return null;

        try
        {
            var sheet = ItemIcons.ReadSheet(Path.Combine(folder, GameSheetPath));
            var perRow = sheet.PixelWidth / Size;
            const int last = GameWalking + GameWalkingCount - 1;
            if (perRow == 0 || (last / perRow + 1) * Size > sheet.PixelHeight)
                return null;

            var looks = new List<JunimoLook>();
            foreach (var color in GameColors)
            {
                var tinted = Tint(sheet, color);
                looks.Add(new JunimoLook(
                    Frames(tinted, GameStanding, GameStandingCount, perRow),
                    Frames(tinted, GameWalking, GameWalkingCount, perRow)));
            }

            return looks[0].Standing.Concat(looks[0].Walking).Cast<BitmapSource>().Any(IsEmpty) ? null : looks;
        }
        catch (Exception error) when (error is IOException or InvalidDataException
            or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }

    private static List<JunimoLook> LoadSprouts()
    {
        // One row per color: standing, squashed, left foot down, right foot down.
        var sheet = new FormatConvertedBitmap(
            new BitmapImage(new Uri("pack://application:,,,/Assets/Sprouts.png")), PixelFormats.Pbgra32, null, 0);
        var looks = new List<JunimoLook>();
        for (var row = 0; row < sheet.PixelHeight / Size; row++)
        {
            var frames = Frames(sheet, row * 4, 4, 4);
            looks.Add(new JunimoLook(
                [frames[0], frames[0], frames[0], frames[1]],
                [frames[2], frames[0], frames[3], frames[0]]));
        }

        return looks;
    }

    private static ImageSource[] Frames(BitmapSource sheet, int first, int count, int perRow) =>
    [
        .. Enumerable.Range(first, count).Select(frame =>
        {
            var picture = new CroppedBitmap(sheet, new Int32Rect(frame % perRow * Size, frame / perRow * Size, Size, Size));
            picture.Freeze();
            return picture;
        }),
    ];

    internal static BitmapSource Tint(BitmapSource sheet, Color color)
    {
        var stride = sheet.PixelWidth * 4;
        var pixels = new byte[stride * sheet.PixelHeight];
        sheet.CopyPixels(pixels, stride, 0);
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = (byte)(pixels[i] * color.B / 255);
            pixels[i + 1] = (byte)(pixels[i + 1] * color.G / 255);
            pixels[i + 2] = (byte)(pixels[i + 2] * color.R / 255);
        }

        return BitmapSource.Create(sheet.PixelWidth, sheet.PixelHeight, 96, 96, PixelFormats.Pbgra32, null, pixels, stride);
    }

    internal static bool IsEmpty(BitmapSource picture)
    {
        var stride = picture.PixelWidth * 4;
        var pixels = new byte[stride * picture.PixelHeight];
        picture.CopyPixels(pixels, stride, 0);
        return pixels.All(value => value == 0);
    }
}
