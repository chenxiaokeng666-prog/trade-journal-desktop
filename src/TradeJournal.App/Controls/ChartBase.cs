using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace TradeJournal.App.Controls;

/// <summary>Shared brushes and text helpers for the hand-drawn charts. Brushes are set with DynamicResource so a theme switch repaints.</summary>
public abstract class ChartBase : FrameworkElement
{
    public static readonly DependencyProperty TextBrushProperty = Reg(nameof(TextBrush), Brushes.Gray);
    public static readonly DependencyProperty GridBrushProperty = Reg(nameof(GridBrush), Brushes.DimGray);
    public static readonly DependencyProperty ProfitBrushProperty = Reg(nameof(ProfitBrush), Brushes.SeaGreen);
    public static readonly DependencyProperty LossBrushProperty = Reg(nameof(LossBrush), Brushes.IndianRed);
    public static readonly DependencyProperty AccentBrushProperty = Reg(nameof(AccentBrush), Brushes.Orange);

    public Brush TextBrush { get => (Brush)GetValue(TextBrushProperty); set => SetValue(TextBrushProperty, value); }
    public Brush GridBrush { get => (Brush)GetValue(GridBrushProperty); set => SetValue(GridBrushProperty, value); }
    public Brush ProfitBrush { get => (Brush)GetValue(ProfitBrushProperty); set => SetValue(ProfitBrushProperty, value); }
    public Brush LossBrush { get => (Brush)GetValue(LossBrushProperty); set => SetValue(LossBrushProperty, value); }
    public Brush AccentBrush { get => (Brush)GetValue(AccentBrushProperty); set => SetValue(AccentBrushProperty, value); }

    protected static DependencyProperty Reg(string name, object defaultValue) =>
        DependencyProperty.Register(name, defaultValue.GetType() == typeof(SolidColorBrush) ? typeof(Brush) : defaultValue.GetType(), typeof(ChartBase), new FrameworkPropertyMetadata(defaultValue, FrameworkPropertyMetadataOptions.AffectsRender));

    protected FormattedText Label(string text, double size = 11, Brush? brush = null) =>
        new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), size, brush ?? TextBrush, VisualTreeHelper.GetDpi(this).PixelsPerDip);

    protected static Brush WithOpacity(Brush brush, double opacity)
    {
        var b = brush.Clone();
        b.Opacity = opacity;
        b.Freeze();
        return b;
    }
}
