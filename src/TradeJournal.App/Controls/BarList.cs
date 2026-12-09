using System.Windows;
using System.Windows.Media;
using TradeJournal.Core.Charts;
using TradeJournal.Core.Stats;

namespace TradeJournal.App.Controls;

/// <summary>Horizontal bars of net P&amp;L per bucket, centred on zero, with trade count and win rate on the right.</summary>
public sealed class BarList : ChartBase
{
    public static readonly DependencyProperty RowsProperty = DependencyProperty.Register(
        nameof(Rows), typeof(IReadOnlyList<BreakdownRow>), typeof(BarList), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

    public IReadOnlyList<BreakdownRow>? Rows { get => (IReadOnlyList<BreakdownRow>?)GetValue(RowsProperty); set => SetValue(RowsProperty, value); }

    private const double RowHeight = 26;

    protected override Size MeasureOverride(Size availableSize) =>
        new(double.IsInfinity(availableSize.Width) ? 300 : availableSize.Width, Math.Max(RowHeight, (Rows?.Count ?? 0) * RowHeight));

    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        drawingContext.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        var rows = Rows;
        if (rows is null || rows.Count == 0)
        {
            return;
        }

        const double keyWidth = 112, statsWidth = 118;
        var barLeft = keyWidth;
        var barWidth = Math.Max(40, ActualWidth - keyWidth - statsWidth);
        var max = (double)rows.Max(r => Math.Abs(r.NetPnl));
        var hasNegative = rows.Any(r => r.NetPnl < 0);
        var scale = hasNegative
            ? new LinearScale(-max, max, barLeft, barLeft + barWidth)
            : new LinearScale(0, max, barLeft, barLeft + barWidth);
        var zero = scale.Map(0);
        drawingContext.DrawLine(new Pen(GridBrush, 1), new Point(zero, 0), new Point(zero, rows.Count * RowHeight));

        for (var i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            var yTop = i * RowHeight;
            var key = Label(r.Key, 12);
            key.MaxTextWidth = keyWidth - 10;
            key.Trimming = TextTrimming.CharacterEllipsis;
            key.MaxLineCount = 1;
            drawingContext.DrawText(key, new Point(0, yTop + ((RowHeight - key.Height) / 2)));

            var x = scale.Map((double)r.NetPnl);
            var rect = new Rect(Math.Min(x, zero), yTop + 6, Math.Max(1.5, Math.Abs(x - zero)), RowHeight - 12);
            drawingContext.DrawRoundedRectangle(r.NetPnl >= 0 ? ProfitBrush : LossBrush, null, rect, 3, 3);

            var stats = Label(FormattableString.Invariant($"{ChartMath.Compact((double)r.NetPnl),7} · {r.Trades,3} · {(r.WinRate is { } wr ? $"{wr * 100:0}%" : "—"),4}"), 11.5);
            drawingContext.DrawText(stats, new Point(ActualWidth - stats.Width, yTop + ((RowHeight - stats.Height) / 2)));
        }
    }
}
