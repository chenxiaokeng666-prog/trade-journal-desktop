using System.Windows;
using System.Windows.Media;

namespace TradeJournal.App.Controls;

/// <summary>Histogram of trade results in R, red below zero and green above.</summary>
public sealed class RHistogram : ChartBase
{
    public static readonly DependencyProperty BucketsProperty = DependencyProperty.Register(
        nameof(Buckets), typeof(IReadOnlyList<(decimal From, int Count)>), typeof(RHistogram), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public IReadOnlyList<(decimal From, int Count)>? Buckets { get => (IReadOnlyList<(decimal From, int Count)>?)GetValue(BucketsProperty); set => SetValue(BucketsProperty, value); }

    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        drawingContext.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        var b = Buckets;
        if (b is null || b.Count == 0 || b.All(x => x.Count == 0))
        {
            return;
        }

        const double bottom = 20;
        var h = ActualHeight - bottom;
        var slot = ActualWidth / b.Count;
        var max = b.Max(x => x.Count);
        for (var i = 0; i < b.Count; i++)
        {
            var bh = h * b[i].Count / max;
            var rect = new Rect((i * slot) + 2, h - bh, Math.Max(1, slot - 4), bh);
            drawingContext.DrawRoundedRectangle(b[i].From < 0 ? LossBrush : ProfitBrush, null, rect, 2, 2);
            if (b[i].From == Math.Round(b[i].From))
            {
                var label = Label(FormattableString.Invariant($"{b[i].From:+0;-0;0}R"), 10.5);
                drawingContext.DrawText(label, new Point((i * slot) - (label.Width / 2), h + 4));
            }
        }
    }
}
