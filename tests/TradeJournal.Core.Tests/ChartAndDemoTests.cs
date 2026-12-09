using TradeJournal.Core.Charts;
using TradeJournal.Core.Demo;

namespace TradeJournal.Core.Tests;

public class ChartAndDemoTests
{
    [Theory]
    [InlineData(0, 97, 0, 100)]
    [InlineData(-130, 420, -200, 600)]
    [InlineData(0.01, 0.083, 0, 0.1)]
    public void Nice_ticks_cover_the_range(double min, double max, double first, double last)
    {
        var ticks = ChartMath.NiceTicks(min, max);
        Assert.Equal(first, ticks[0], 9);
        Assert.Equal(last, ticks[^1], 9);
        Assert.InRange(ticks.Count, 3, 9);
    }

    [Fact]
    public void Nice_ticks_handle_a_flat_series() => Assert.True(ChartMath.NiceTicks(5, 5).Count >= 2);

    [Fact]
    public void Polyline_includes_zero_and_spans_the_box()
    {
        var (points, ticks, y) = ChartMath.Polyline([10, 40, 25], 0, 0, 200, 100);
        Assert.Equal(0, points[0].X);
        Assert.Equal(200, points[^1].X);
        Assert.Equal(0, ticks[0]);
        Assert.Equal(100, y.Map(0));
        Assert.True(points[1].Y < points[0].Y);
    }

    [Fact]
    public void Polyline_of_nothing_is_empty() => Assert.Empty(ChartMath.Polyline([], 0, 0, 10, 10).Points);

    [Theory]
    [InlineData(12.5, "12.5")]
    [InlineData(1234, "1.2k")]
    [InlineData(-2500000, "-2.5M")]
    [InlineData(150000, "150k")]
    [InlineData(3000, "3k")]
    public void Compact_labels(double v, string expected) => Assert.Equal(expected, ChartMath.Compact(v));

    [Fact]
    public void Demo_is_deterministic_and_complete()
    {
        var a = DemoJournal.Generate(50, seed: 3);
        var b = DemoJournal.Generate(50, seed: 3);
        Assert.Equal(a.Select(t => (t.ExternalId, t.NetPnl)), b.Select(t => (t.ExternalId, t.NetPnl)));
        Assert.All(a, t =>
        {
            Assert.True(t.ClosedAt > t.OpenedAt);
            Assert.NotNull(t.RMultiple);
            Assert.NotEmpty(t.Tags);
        });
        Assert.Equal(50, a.Select(t => t.ExternalId).Distinct().Count());
    }

    [Fact]
    public void Linear_scale_maps_endpoints_and_degenerate_domain()
    {
        var s = new LinearScale(0, 10, 100, 0);
        Assert.Equal(100, s.Map(0));
        Assert.Equal(0, s.Map(10));
        Assert.Equal(50, new LinearScale(3, 3, 0, 100).Map(3));
    }
}
