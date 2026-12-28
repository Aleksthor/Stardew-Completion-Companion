using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace StardewTracker;

/// <summary>
/// Builds a page's farm out of the buildings, trees, crops and animals in the player's own copy of the game.
/// In Unity terms it places sprites on a background, sorts them by how far down they stand, and bakes one texture.
/// </summary>
public static class FarmPainter
{
    // The scene in the game's pixels, each of which becomes a block of 2 by 2.
    private const int Width = 960;
    private const int Height = 600;
    private const int Scale = 2;
    private const int Tile = 16;

    private const int FieldX = 20;
    private const int FieldY = 384;
    private const int FieldColumns = 8;

    // How far apart the trees at the edge of the forest stand.
    private const int ForestStep = 34;

    private static readonly Color Night = Color.FromRgb(0x92, 0x88, 0xCC);

    /// <summary>The page's farm, or null when it has none or the game's pictures can't be used.</summary>
    public static ImageSource? Paint(string page)
    {
        if (ItemIcons.GameFolder is not { } folder || LookOf(page) is not { } look)
            return null;

        var farm = new Farm(Path.Combine(folder, "Content"), look.Tint);
        AddBuildings(farm);
        AddForest(farm, look);
        if (!farm.IsComplete)
            return null;

        // The rest is nice to have, so the farm goes on without what can't be read.
        AddOrchard(farm, look);
        AddCrops(farm, look);
        if (look.Season != "winter")
            AddAnimals(farm);
        return farm.Bake(new BitmapImage(new Uri(
            $"pack://application:,,,/Assets/Scenes/Ground%20{Uri.EscapeDataString(page)}.png")));
    }

    private static Look? LookOf(string page) => page switch
    {
        // Each crop is its row in the game's crop picture and the column where it is ready to pick.
        "Spring" => new Look("spring", 0, [(2, 6), (0, 5), (36, 6), (3, 6), (5, 5)]),
        "Summer" => new Look("summer", 1, [(15, 6), (7, 6), (9, 6), (14, 6), (13, 6)]),
        "Fall" => new Look("fall", 2, [(15, 6), (18, 6), (21, 6), (16, 6), (18, 6)]),
        "Winter" => new Look("winter", 3, []),
        "Any season" => new Look("spring", 0, [(24, 6), (14, 6), (24, 6), (14, 6), (24, 6)], Night),
        _ => null,
    };

    private static void AddBuildings(Farm farm)
    {
        farm.Require(farm.Add("Buildings/Barn", new Int32Rect(0, 0, 112, 112), 28, 292, shadow: true));
        farm.Require(farm.Add("Buildings/Coop", new Int32Rect(0, 0, 96, 112), 822, 446, shadow: true));

        // The farmhouse after its first upgrade.
        farm.Require(farm.Add("Buildings/houses", new Int32Rect(0, 144, 160, 144), 792, 294, shadow: true));
    }

    private static void AddForest(Farm farm, Look look)
    {
        // The game's three common trees, and nothing random, so the forest is the same every time.
        for (var i = 0; i * ForestStep < Width + ForestStep; i++)
        {
            var kind = (i * 7 % 5) switch { 0 or 3 => 1, 1 or 4 => 2, _ => 3 };
            var added = AddTree(farm, look, kind, i * ForestStep, 226 + (i * 5 % 4 * 4));
            if (i == 0)
                farm.Require(added);
        }
    }

    private static bool AddTree(Farm farm, Look look, int kind, int x, int y)
    {
        // Pines have no summer picture of their own.
        var sheet = $"TerrainFeatures/tree{kind}_{look.Season}";
        if (!farm.Has(sheet))
            sheet = $"TerrainFeatures/tree{kind}_spring";
        return farm.Add(sheet, new Int32Rect(32, 96, 16, 32), x - 8, y)
            && farm.Add(sheet, new Int32Rect(0, 0, 48, 96), x - 24, y);
    }

    private static void AddOrchard(Farm farm, Look look)
    {
        // Fruit trees around the buildings: cherry, apple and peach. Cherry is the pink one in spring.
        (int Row, int X, int Y)[] trees = look.Season == "winter"
            ? [(0, 164, 262), (0, 770, 262), (3, 40, 440), (5, 110, 462)]
            : [(0, 164, 262), (0, 770, 262), (0, 6, 300), (0, 954, 306), (3, 790, 478), (5, 944, 484)];
        foreach (var (row, x, y) in trees)
        {
            var top = row * 5 * Tile;
            farm.Add("TileSheets/fruitTrees", new Int32Rect(384, top + 48, 48, 32), x - 24, y);
            farm.Add("TileSheets/fruitTrees", new Int32Rect((12 + look.SeasonIndex * 3) * Tile, top, 48, 64), x - 24, y - Tile, sortY: y);
        }
    }

    private static void AddCrops(Farm farm, Look look)
    {
        for (var row = 0; row < look.Crops.Length; row++)
        {
            var (crop, stage) = look.Crops[row];
            var picture = new Int32Rect(crop % 2 * 128 + stage * Tile, crop / 2 * 32, Tile, 32);
            for (var column = 0; column < FieldColumns; column++)
                farm.Add("TileSheets/crops", picture, FieldX + column * Tile, FieldY + (row + 1) * Tile - 2);
        }
    }

    private static void AddAnimals(Farm farm)
    {
        // In every animal picture the first row faces you and the second faces right.
        AddAnimal("White Cow", 32, 24, 340, facing: 1);
        AddAnimal("Brown Cow", 32, 84, 356, facing: 0);
        AddAnimal("Sheep", 32, 126, 330, facing: -1);
        AddAnimal("White Chicken", 16, 838, 470, facing: 1);
        AddAnimal("Brown Chicken", 16, 872, 482, facing: 0);
        AddAnimal("White Chicken", 16, 906, 466, facing: -1);
        AddAnimal("Rabbit", 16, 812, 492, facing: 1);
        AddAnimal("Pig", 32, 900, 332, facing: -1);

        void AddAnimal(string name, int size, int x, int y, int facing) => farm.Add($"Animals/{name}",
            new Int32Rect(0, facing == 0 ? 0 : size, size, size), x, y, flip: facing < 0, shadow: true);
    }

    /// <param name="Season">The season as the game writes it in file names.</param>
    private sealed record Look(string Season, int SeasonIndex, (int Row, int Stage)[] Crops, Color? Tint = null);

    /// <summary>The sprites placed so far.</summary>
    private sealed class Farm(string content, Color? tint)
    {
        private readonly Dictionary<string, BitmapSource?> _sheets = [];
        private readonly List<Sprite> _sprites = [];

        /// <summary>False once something the farm can't do without is missing.</summary>
        public bool IsComplete { get; private set; } = true;

        public void Require(bool added) => IsComplete &= added;

        public bool Has(string sheet) => Load(sheet) is not null;

        /// <summary>Places a piece of a game picture by its left edge and the line it stands on.</summary>
        /// <returns>False when the picture is missing, too small, or empty there.</returns>
        public bool Add(string sheet, Int32Rect area, int x, int bottom, bool flip = false, bool shadow = false, int? sortY = null)
        {
            if (Load(sheet) is not { } picture || area.X + area.Width > picture.PixelWidth
                || area.Y + area.Height > picture.PixelHeight)
                return false;

            var piece = new CroppedBitmap(picture, area);
            if (JunimoLook.IsEmpty(piece))
                return false;

            _sprites.Add(new Sprite(piece, new Rect(x, bottom - area.Height, area.Width, area.Height),
                sortY ?? bottom, flip, shadow));
            return true;
        }

        public ImageSource Bake(BitmapSource ground)
        {
            var visual = new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.NearestNeighbor);
            using (var drawing = visual.RenderOpen())
            {
                drawing.DrawImage(ground, new Rect(0, 0, Width * Scale, Height * Scale));
                drawing.PushTransform(new ScaleTransform(Scale, Scale));

                var shade = new SolidColorBrush(Color.FromArgb(0x38, 0x20, 0x18, 0x40));
                foreach (var sprite in _sprites.OrderBy(sprite => sprite.SortY))
                {
                    var area = sprite.Area;
                    if (sprite.HasShadow)
                    {
                        drawing.DrawEllipse(shade, null, new Point(area.X + area.Width / 2, area.Bottom - 1),
                            area.Width * 0.46, Math.Min(6, area.Width * 0.12));
                    }

                    if (sprite.IsFlipped)
                        drawing.PushTransform(new ScaleTransform(-1, 1, area.X + area.Width / 2, 0));
                    drawing.DrawImage(sprite.Picture, area);
                    if (sprite.IsFlipped)
                        drawing.Pop();
                }

                drawing.Pop();
            }

            var baked = new RenderTargetBitmap(Width * Scale, Height * Scale, 96, 96, PixelFormats.Pbgra32);
            baked.Render(visual);
            baked.Freeze();
            return baked;
        }

        private BitmapSource? Load(string sheet)
        {
            if (_sheets.TryGetValue(sheet, out var picture))
                return picture;

            try
            {
                picture = ItemIcons.ReadSheet(Path.Combine(content, sheet + ".xnb"));
                if (tint is { } color)
                    picture = JunimoLook.Tint(picture, color);
            }
            catch (Exception error) when (error is IOException or InvalidDataException
                or UnauthorizedAccessException or ArgumentException)
            {
                picture = null;
            }

            return _sheets[sheet] = picture;
        }

        private sealed record Sprite(ImageSource Picture, Rect Area, int SortY, bool IsFlipped, bool HasShadow);
    }
}
