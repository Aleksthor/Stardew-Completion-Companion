using System.Windows;
using System.Windows.Controls;

namespace StardewTracker;

/// <summary>
/// Puts its children side by side in rows. Each one moves up into the first row that still has room for it,
/// so a few small bundles share a row instead of leaving most of it empty.
/// All of them follow one grid of equal columns: a bundle of three boxes is exactly as wide as three bundles of one.
/// In Unity terms it is a custom LayoutGroup: MeasureOverride asks for sizes, ArrangeOverride sets positions.
/// </summary>
public sealed class PackedRowsPanel : Panel
{
    /// <summary>The space between bundles, both sideways and between rows.</summary>
    private const double Gap = 6;

    /// <summary>The space a bundle's card keeps free on each side of its boxes. The same as in PartGroup's template.</summary>
    private const double CardPadding = 5;

    /// <summary>
    /// The space between two boxes in one bundle. It equals the space between boxes of neighboring bundles,
    /// which is what makes the columns line up. The same as ItemBox's right margin.
    /// </summary>
    private const double BoxGap = Gap + 2 * CardPadding;

    private const double SmallestBox = 254;

    /// <summary>How wide each box is. Set by the panel, and passed down to every box in it.</summary>
    public static readonly DependencyProperty BoxWidthProperty = DependencyProperty.RegisterAttached(
        "BoxWidth", typeof(double), typeof(PackedRowsPanel), new FrameworkPropertyMetadata(SmallestBox,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static double GetBoxWidth(DependencyObject element) => (double)element.GetValue(BoxWidthProperty);

    public static void SetBoxWidth(DependencyObject element, double value) => element.SetValue(BoxWidthProperty, value);

    protected override Size MeasureOverride(Size available)
    {
        // As many columns as fit, widened to fill the row.
        if (double.IsFinite(available.Width))
        {
            var columns = Math.Max(1, Math.Floor((available.Width + Gap) / (SmallestBox + BoxGap)));
            SetBoxWidth(this, Math.Max(SmallestBox, Math.Floor((available.Width + Gap) / columns) - BoxGap));
        }

        foreach (UIElement child in InternalChildren)
            child.Measure(new Size(available.Width, double.PositiveInfinity));

        var rows = Pack(available.Width);
        return new Size(
            rows.Count == 0 ? 0 : rows.Max(row => row.Width),
            rows.Sum(row => row.Height) + Gap * Math.Max(0, rows.Count - 1));
    }

    protected override Size ArrangeOverride(Size size)
    {
        foreach (UIElement child in InternalChildren)
        {
            if (IsHidden(child))
                child.Arrange(new Rect());
        }

        double y = 0;
        foreach (var row in Pack(size.Width))
        {
            double x = 0;
            foreach (var child in row.Children)
            {
                child.Arrange(new Rect(x, y, child.DesiredSize.Width, row.Height));
                x += child.DesiredSize.Width + Gap;
            }

            y += row.Height + Gap;
        }

        return size;
    }

    private static bool IsHidden(UIElement child) => child.DesiredSize.Width == 0 || child.DesiredSize.Height == 0;

    private List<Row> Pack(double width)
    {
        var rows = new List<Row>();
        foreach (UIElement child in InternalChildren)
        {
            // A hidden bundle has no size, and shouldn't leave a gap.
            var size = child.DesiredSize;
            if (IsHidden(child))
                continue;

            // Rounding can make a child that exactly fits look a hair too wide.
            var row = rows.Find(row => row.Width + Gap + size.Width <= width + 0.01);
            if (row is null)
                rows.Add(row = new Row { Width = -Gap });
            row.Children.Add(child);
            row.Width += Gap + size.Width;
            row.Height = Math.Max(row.Height, size.Height);
        }

        return rows;
    }

    private sealed class Row
    {
        public List<UIElement> Children { get; } = [];

        public double Width { get; set; }

        public double Height { get; set; }
    }
}
