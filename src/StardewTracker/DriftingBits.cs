using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace StardewTracker;

/// <summary>
/// Petals, leaves, snow or fireflies drifting over the scenery, depending on the page.
/// This is what a Particle System does in Unity: a list of particles that is moved and redrawn every tick.
/// </summary>
public sealed class DriftingBits : FrameworkElement
{
    private const double Block = 3;

    public static readonly DependencyProperty PageProperty = DependencyProperty.Register(
        nameof(Page), typeof(string), typeof(DriftingBits),
        new FrameworkPropertyMetadata("", (bits, _) => ((DriftingBits)bits).Scatter()));

    private static readonly (int X, int Y)[] Petal = [(0, 0), (1, 0), (0, 1)];
    private static readonly (int X, int Y)[] Leaf = [(1, 0), (0, 1), (1, 1), (2, 1), (1, 2)];
    private static readonly (int X, int Y)[] Dot = [(0, 0)];
    private static readonly (int X, int Y)[] Flake = [(0, 0), (1, 0), (0, 1), (1, 1)];

    private readonly DispatcherTimer _timer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(66) };
    private readonly Random _random = new();
    private readonly List<Bit> _bits = [];
    private Look _look = LookOf("");

    public DriftingBits()
    {
        IsHitTestVisible = false;
        _timer.Tick += (_, _) => Drift();
        IsVisibleChanged += (_, _) => _timer.IsEnabled = IsVisible && SystemParameters.ClientAreaAnimation;
        SizeChanged += (_, _) => Scatter();
    }

    public string Page
    {
        get => (string)GetValue(PageProperty);
        set => SetValue(PageProperty, value);
    }

    protected override void OnRender(DrawingContext drawing)
    {
        foreach (var bit in _bits)
        {
            // Floating lights blink, everything that falls stays visible.
            var opacity = _look.Fall > 0 ? 0.9 : Math.Max(0, Math.Sin(bit.Age * 1.4));
            drawing.PushOpacity(opacity);
            var x = Math.Round(bit.X + Math.Sin(bit.Age) * _look.Sway);
            foreach (var (blockX, blockY) in _look.Shape)
                drawing.DrawRectangle(bit.Brush, null, new Rect(x + blockX * Block, Math.Round(bit.Y) + blockY * Block, Block, Block));
            drawing.Pop();
        }
    }

    private void Scatter()
    {
        _look = LookOf(Page);
        _bits.Clear();
        if (ActualWidth > 0 && ActualHeight > 0)
        {
            for (var i = 0; i < _look.Count; i++)
            {
                _bits.Add(new Bit
                {
                    X = _random.NextDouble() * ActualWidth,
                    Y = _random.NextDouble() * ActualHeight,
                    Age = _random.NextDouble() * Math.Tau,
                    Speed = 0.6 + _random.NextDouble() * 0.8,
                    Brush = _look.Brushes[_random.Next(_look.Brushes.Length)],
                });
            }
        }

        InvalidateVisual();
    }

    private void Drift()
    {
        // Hold still while another window is in use, to leave the computer's power to the game.
        if (Window.GetWindow(this) is not { IsActive: true })
            return;

        foreach (var bit in _bits)
        {
            bit.Age += 0.065 * bit.Speed;
            bit.X += _look.Wind * bit.Speed;
            bit.Y += _look.Fall * bit.Speed;
            if (bit.Y > ActualHeight)
                (bit.X, bit.Y) = (_random.NextDouble() * ActualWidth, -10);
            if (bit.X > ActualWidth)
                bit.X = -10;
        }

        InvalidateVisual();
    }

    private static Look LookOf(string page) => page switch
    {
        "Spring" => new Look(Petal, 34, Fall: 1.4, Wind: 0.8, Sway: 14, Colors("#FFC2DA", "#FFE3EE", "#FF9DC0")),
        "Summer" => new Look(Dot, 30, Fall: 0.4, Wind: 0.8, Sway: 18, Colors("#FFF6C8", "#FFFFFF", "#FFE27A")),
        "Fall" => new Look(Leaf, 26, Fall: 1.8, Wind: 1.1, Sway: 20, Colors("#F4814E", "#FFBE74", "#C9583F")),
        "Winter" => new Look(Flake, 60, Fall: 1.6, Wind: 0.3, Sway: 10, Colors("#FFFFFF", "#FFFFFF", "#E3EBFF")),
        "Rarecrows" => new Look(Dot, 30, Fall: 0.4, Wind: 0.8, Sway: 18, Colors("#FFF6C8", "#FFFFFF", "#FFE27A")),
        "Festivals" => new Look(Dot, 44, Fall: 1.1, Wind: 0.5, Sway: 16, Colors("#FF9DC0", "#FFE27A", "#BDE3FF", "#CDB8F5")),
        "Mining" => new Look(Dot, 40, Fall: 0, Wind: 0, Sway: 4, Colors("#FFD3E6", "#D2F1FF", "#E3D3FF")),
        "Artifacts" => new Look(Dot, 30, Fall: 0, Wind: 0, Sway: 4, Colors("#FFFFFF", "#FFF0D0")),
        _ => new Look(Flake, 34, Fall: 0, Wind: 0.2, Sway: 26, Colors("#FFF7B0", "#FFE48A")),
    };

    private static Brush[] Colors(params string[] colors) => [.. colors.Select(color =>
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    })];

    private sealed record Look((int X, int Y)[] Shape, int Count, double Fall, double Wind, double Sway, Brush[] Brushes);

    private sealed class Bit
    {
        public double X { get; set; }

        public double Y { get; set; }

        public double Age { get; set; }

        public required double Speed { get; init; }

        public required Brush Brush { get; init; }
    }
}
