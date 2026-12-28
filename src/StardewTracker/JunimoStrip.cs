using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace StardewTracker;

/// <summary>
/// Junimos wandering along the bottom of the window. They hop when something gets done, or when you click one.
/// In Unity terms it is one MonoBehaviour that moves a few sprites in Update.
/// </summary>
public sealed class JunimoStrip : FrameworkElement
{
    private const double SpriteSize = JunimoLook.Size * 3;
    private const double HopHeight = 22;
    private const int HopTicks = 7;
    private const double WalkSpeed = 2.6;

    /// <summary>How many things are done. The Junimos hop when it goes up.</summary>
    public static readonly DependencyProperty DoneProperty = DependencyProperty.Register(
        nameof(Done), typeof(int), typeof(JunimoStrip), new FrameworkPropertyMetadata(0, OnDoneChanged));

    private readonly DispatcherTimer _timer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(66) };
    private readonly Random _random = new();
    private List<Junimo> _junimos = [];
    private int _tick;

    public JunimoStrip()
    {
        Height = SpriteSize + HopHeight;
        ClipToBounds = false;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);
        _timer.Tick += (_, _) => Update();
        IsVisibleChanged += (_, _) => _timer.IsEnabled = IsVisible && SystemParameters.ClientAreaAnimation;
        SizeChanged += (_, _) => KeepInside();
    }

    public int Done
    {
        get => (int)GetValue(DoneProperty);
        set => SetValue(DoneProperty, value);
    }

    public void Show(IReadOnlyList<JunimoLook> looks)
    {
        // Spread them out by share of the width, because the strip has no size yet when the window opens.
        _junimos = looks.Select((look, i) => new Junimo(look) { Place = (i + 0.5) / looks.Count, Rest = _random.Next(10, 120) }).ToList();
        KeepInside();
    }

    protected override void OnRender(DrawingContext drawing)
    {
        foreach (var junimo in _junimos)
        {
            var frames = junimo.IsWalking ? junimo.Look.Walking : junimo.Look.Standing;
            var frame = frames[(_tick / (junimo.IsWalking ? 2 : 5) + junimo.Offset) % frames.Length];
            var area = AreaOf(junimo);

            if (junimo.FacesLeft)
                drawing.PushTransform(new ScaleTransform(-1, 1, area.X + area.Width / 2, 0));
            drawing.DrawImage(frame, area);
            if (junimo.FacesLeft)
                drawing.Pop();
        }
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        var point = e.GetPosition(this);
        if (_junimos.LastOrDefault(junimo => AreaOf(junimo).Contains(point)) is not { } clicked)
            return;
        clicked.Hop = HopTicks;
        e.Handled = true;
    }

    private static void OnDoneChanged(DependencyObject strip, DependencyPropertyChangedEventArgs change)
    {
        if ((int)change.NewValue <= (int)change.OldValue)
            return;

        // One after the other, like a wave.
        var delay = 0;
        foreach (var junimo in ((JunimoStrip)strip)._junimos.OrderBy(junimo => junimo.X))
            junimo.Hop = HopTicks + delay++;
    }

    private Rect AreaOf(Junimo junimo)
    {
        var height = junimo.Hop is > 0 and <= HopTicks ? Math.Sin(Math.PI * junimo.Hop / HopTicks) * HopHeight : 0;
        return new Rect(Math.Round(junimo.X), Math.Round(ActualHeight - SpriteSize - height), SpriteSize, SpriteSize);
    }

    private void KeepInside()
    {
        var room = Math.Max(0, ActualWidth - SpriteSize);
        if (room == 0)
            return;
        foreach (var junimo in _junimos)
        {
            junimo.X = junimo.Place * room;
            junimo.Target = junimo.X;
        }

        InvalidateVisual();
    }

    private void Update()
    {
        // Hold still while another window is in use, to leave the computer's power to the game.
        if (Window.GetWindow(this) is not { IsActive: true })
            return;

        _tick++;
        var room = Math.Max(1, ActualWidth - SpriteSize);
        foreach (var junimo in _junimos)
        {
            if (junimo.Hop > 0)
            {
                junimo.Hop--;
            }
            else if (junimo.IsWalking)
            {
                var step = Math.Clamp(junimo.Target - junimo.X, -WalkSpeed, WalkSpeed);
                junimo.X += step;
                junimo.Place = junimo.X / room;
                if (!junimo.IsWalking)
                    junimo.Rest = _random.Next(30, 160);
            }
            else if (--junimo.Rest <= 0)
            {
                junimo.Target = Math.Clamp(junimo.X + _random.Next(-220, 221), 0, room);
                junimo.FacesLeft = junimo.Target < junimo.X;
            }
        }

        InvalidateVisual();
    }

    private sealed class Junimo(JunimoLook look)
    {
        public JunimoLook Look { get; } = look;

        /// <summary>Keeps them from all blinking at the same moment.</summary>
        public int Offset { get; } = Random.Shared.Next(8);

        public double X { get; set; }

        public double Target { get; set; }

        /// <summary>How far along the strip it is, from 0 to 1, so it keeps its spot when the window is resized.</summary>
        public double Place { get; set; }

        public int Rest { get; set; }

        public int Hop { get; set; }

        public bool FacesLeft { get; set; }

        public bool IsWalking => Math.Abs(Target - X) > 0.01;
    }
}
