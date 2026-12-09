namespace TradeJournal.Core.Charts;

/// <summary>Maps a value range onto a pixel range. Used by the WPF chart controls and the SVG preview renderer alike.</summary>
public readonly record struct LinearScale(double DomainMin, double DomainMax, double RangeMin, double RangeMax)
{
    public double Map(double value)
    {
        var span = DomainMax - DomainMin;
        if (span == 0)
        {
            return (RangeMin + RangeMax) / 2;
        }

        return RangeMin + ((value - DomainMin) / span * (RangeMax - RangeMin));
    }
}

/// <summary>A point in pixel space.</summary>
public readonly record struct ChartPoint(double X, double Y);

public static class ChartMath
{
    /// <summary>
    /// "Nice" axis ticks (1, 2, 2.5, 5 × 10ⁿ steps) that cover [min, max] with about <paramref name="target"/> ticks.
    /// The first tick is ≤ min and the last is ≥ max.
    /// </summary>
    public static IReadOnlyList<double> NiceTicks(double min, double max, int target = 5)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(target, 2);

        if (double.IsNaN(min) || double.IsNaN(max))
        {
            return [];
        }

        if (min > max)
        {
            (min, max) = (max, min);
        }

        if (min == max)
        {
            var pad = Math.Abs(min) > 0 ? Math.Abs(min) * 0.1 : 1;
            min -= pad;
            max += pad;
        }

        var raw = (max - min) / (target - 1);
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        var step = new[] { 1, 2, 2.5, 5, 10 }.Select(m => m * magnitude).First(s => s >= raw);
        var start = Math.Floor(min / step) * step;
        var end = Math.Ceiling(max / step) * step;
        var ticks = new List<double>();
        for (var v = start; v <= end + (step / 2); v += step)
        {
            ticks.Add(Math.Round(v / step) * step);
        }

        return ticks;
    }

    /// <summary>
    /// Pixel polyline for a series of (x, y) values inside a plot box, plus the y-ticks used. The y axis always
    /// includes zero so the eye can see whether the curve is above or below break-even.
    /// </summary>
    public static (IReadOnlyList<ChartPoint> Points, IReadOnlyList<double> YTicks, LinearScale Y) Polyline(
        IReadOnlyList<double> values, double left, double top, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Count == 0)
        {
            return ([], [], new LinearScale(0, 1, top + height, top));
        }

        var ticks = NiceTicks(Math.Min(0, values.Min()), Math.Max(0, values.Max()));
        var y = new LinearScale(ticks[0], ticks[^1], top + height, top);
        var x = new LinearScale(0, Math.Max(1, values.Count - 1), left, left + width);
        var points = values.Select((v, i) => new ChartPoint(x.Map(i), y.Map(v))).ToList();
        return (points, ticks, y);
    }

    /// <summary>Short money label: 1234 → "1.2k", -2500000 → "-2.5M", 12.5 → "12.5".</summary>
    public static string Compact(double value)
    {
        var abs = Math.Abs(value);
        var (div, suffix) = abs switch
        {
            >= 1_000_000 => (1_000_000d, "M"),
            >= 1_000 => (1_000d, "k"),
            _ => (1d, string.Empty),
        };
        var scaled = value / div;
        var text = Math.Abs(scaled) >= 100 || scaled == Math.Round(scaled)
            ? scaled.ToString("0", System.Globalization.CultureInfo.InvariantCulture)
            : scaled.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        return text + suffix;
    }
}
