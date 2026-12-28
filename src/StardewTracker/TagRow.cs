using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using StardewTracker.Core;

namespace StardewTracker;

/// <summary>
/// Draws colored tags next to each other. When they don't all fit, the last one says how many more there are.
/// It draws them itself instead of using a control for each, because a page can have hundreds.
/// </summary>
public sealed class TagRow : FrameworkElement
{
    private const double SidePadding = 7;
    private const double Gap = 4;
    private const double RowGap = 2;

    public static readonly DependencyProperty TagsProperty = DependencyProperty.Register(
        nameof(Tags), typeof(IReadOnlyList<Tag>), typeof(TagRow), Redraws(null));

    public static readonly DependencyProperty SingleProperty = DependencyProperty.Register(
        nameof(Single), typeof(Tag), typeof(TagRow), Redraws(null));

    public static readonly DependencyProperty RowsProperty = DependencyProperty.Register(
        nameof(Rows), typeof(int), typeof(TagRow), Redraws(1));

    public static readonly DependencyProperty FontSizeProperty = DependencyProperty.Register(
        nameof(FontSize), typeof(double), typeof(TagRow), Redraws(12.0));

    private readonly List<(FormattedText Text, Brush Color, Rect Area)> _drawn = [];

    public IReadOnlyList<Tag>? Tags
    {
        get => (IReadOnlyList<Tag>?)GetValue(TagsProperty);
        set => SetValue(TagsProperty, value);
    }

    /// <summary>For when there is only one.</summary>
    public Tag? Single
    {
        get => (Tag?)GetValue(SingleProperty);
        set => SetValue(SingleProperty, value);
    }

    /// <summary>The most rows it may use.</summary>
    public int Rows
    {
        get => (int)GetValue(RowsProperty);
        set => SetValue(RowsProperty, value);
    }

    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    /// <summary>The color of a kind of tag, from Theme.xaml.</summary>
    internal static Brush ColorOf(TagKind kind) => (Brush)Application.Current.FindResource($"{kind}TagBrush");

    protected override Size MeasureOverride(Size available)
    {
        _drawn.Clear();
        var tags = Single is { } single ? [single] : Tags ?? [];
        if (tags.Count == 0)
            return default;

        // Drop tags from the end until the rest fits, together with the one that counts them.
        for (var shown = tags.Count; shown >= 1; shown--)
        {
            if (Place(tags, shown, available.Width) || shown == 1)
                break;
        }
        return new Size(Math.Min(_drawn.Max(tag => tag.Area.Right), available.Width), _drawn.Max(tag => tag.Area.Bottom));
    }

    protected override void OnRender(DrawingContext drawing)
    {
        foreach (var (text, color, area) in _drawn)
        {
            drawing.DrawRoundedRectangle(color, null, area, area.Height / 2, area.Height / 2);
            drawing.DrawText(text, new Point(area.X + SidePadding, area.Y + (area.Height - text.Height) / 2));
        }
    }

    /// <summary>Lays out the first tags. Returns false when that takes too many rows.</summary>
    private bool Place(IReadOnlyList<Tag> tags, int shown, double width)
    {
        _drawn.Clear();
        double x = 0, y = 0;
        var row = 1;
        for (var n = 0; n <= shown; n++)
        {
            var isCount = n == shown;
            if (isCount && shown == tags.Count)
                break;
            var text = Write(isCount ? $"+{tags.Count - shown}" : tags[n].Text);
            var color = ColorOf(isCount ? TagKind.EverySeason : tags[n].Kind);
            var height = Math.Ceiling(text.Height) + 1;
            text.MaxTextWidth = Math.Max(1, Math.Min(Math.Ceiling(text.Width) + 1, width - 2 * SidePadding));
            var tagWidth = text.MaxTextWidth + 2 * SidePadding;
            if (x > 0 && x + tagWidth > width)
            {
                x = 0;
                y += height + RowGap;
                row++;
            }
            _drawn.Add((text, color, new Rect(x, y, tagWidth, height)));
            x += tagWidth + Gap;
        }
        return row <= Rows;
    }

    private FormattedText Write(string text) => new(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
        new Typeface(TextElement.GetFontFamily(this), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
        FontSize, (Brush)FindResource("TextBrush"), VisualTreeHelper.GetDpi(this).PixelsPerDip)
    {
        MaxLineCount = 1,
        Trimming = TextTrimming.CharacterEllipsis,
    };

    private static FrameworkPropertyMetadata Redraws(object? value) => new(value,
        FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender);
}

/// <summary>The color of a season's tags for the page of that season, and nothing for the other pages.</summary>
public sealed class SeasonBrushConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Enum.TryParse<Season>(value as string, out var season) ? TagRow.ColorOf(Enum.Parse<TagKind>(season.ToString())) : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
