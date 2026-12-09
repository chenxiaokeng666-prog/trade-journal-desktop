using System.Windows;
using System.Windows.Media;
using TradeJournal.Core.Charts;
using TradeJournal.Core.Stats;

namespace TradeJournal.App.Controls;

/// <summary>Cumulative net P&amp;L with a zero line, nice y ticks, a filled area and the drawdown shaded under the peak.</summary>
public sealed class EquityChart : ChartBase
{
    public static readonly DependencyProperty PointsProperty = DependencyProperty.Register(
        nameof(Points), typeof(IReadOnlyList<EquityPoint>), typeof(EquityChart), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public IReadOnlyList<EquityPoint>? Points { get => (IReadOnlyList<EquityPoint>?)GetValue(PointsProperty); set => SetValue(PointsProperty, value); }

    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        drawingContext.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        var pts = Points;
        if (pts is null || pts.Count < 2 || ActualWidth < 80 || ActualHeight < 60)
        {
            return;
        }

        const double left = 52, top = 8, bottom = 22, right = 8;
        double w = ActualWidth - left - right, h = ActualHeight - top - bottom;
        var values = pts.Select(p => (double)p.Cumulative).ToList();
        var (line, ticks, y) = ChartMath.Polyline(values, left, top, w, h);

        var gridPen = new Pen(GridBrush, 1);
        foreach (var t in ticks)
        {
            var py = Math.Round(y.Map(t)) + 0.5;
            drawingContext.DrawLine(t == 0 ? new Pen(TextBrush, 0.6) { DashStyle = DashStyles.Dash } : gridPen, new Point(left, py), new Point(left + w, py));
            var label = Label(ChartMath.Compact(t));
            drawingContext.DrawText(label, new Point(left - 8 - label.Width, py - (label.Height / 2)));
        }

        // Date labels: first, middle, last.
        foreach (var i in new[] { 0, pts.Count / 2, pts.Count - 1 })
        {
            var label = Label(pts[i].Time.ToLocalTime().ToString("dd MMM", Fmt()));
            var x = Math.Clamp(line[i].X - (label.Width / 2), left, left + w - label.Width);
            drawingContext.DrawText(label, new Point(x, top + h + 6));
        }

        var zeroY = y.Map(0);
        var final = values[^1];
        var lineBrush = final >= 0 ? ProfitBrush : LossBrush;
        var area = new StreamGeometry();
        using (var g = area.Open())
        {
            g.BeginFigure(new Point(line[0].X, zeroY), true, true);
            g.PolyLineTo(line.Select(p => new Point(p.X, p.Y)).ToList(), true, true);
            g.LineTo(new Point(line[^1].X, zeroY), true, true);
        }

        area.Freeze();
        drawingContext.DrawGeometry(WithOpacity(lineBrush, 0.12), null, area);

        var stroke = new StreamGeometry();
        using (var g = stroke.Open())
        {
            g.BeginFigure(new Point(line[0].X, line[0].Y), false, false);
            g.PolyLineTo(line.Skip(1).Select(p => new Point(p.X, p.Y)).ToList(), true, true);
        }

        stroke.Freeze();
        drawingContext.DrawGeometry(null, new Pen(lineBrush, 2) { LineJoin = PenLineJoin.Round }, stroke);
        drawingContext.DrawEllipse(lineBrush, null, new Point(line[^1].X, line[^1].Y), 3.5, 3.5);
    }

    private static System.Globalization.CultureInfo Fmt() => System.Globalization.CultureInfo.InvariantCulture;
}
