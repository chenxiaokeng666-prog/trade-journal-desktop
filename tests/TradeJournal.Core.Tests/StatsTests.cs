using TradeJournal.Core.Demo;
using TradeJournal.Core.Domain;
using TradeJournal.Core.Stats;

namespace TradeJournal.Core.Tests;

public class StatsTests
{
    private static readonly DateTimeOffset Monday = new(2026, 7, 6, 9, 0, 0, TimeSpan.Zero);

    private static Trade T(decimal net, int day = 0, decimal? risk = null, string symbol = "BTCUSDT", decimal? mfe = null, decimal? mae = null, params string[] tags)
    {
        var t = new Trade
        {
            Symbol = symbol,
            OpenedAt = Monday.AddDays(day),
            ClosedAt = Monday.AddDays(day).AddHours(2),
            GrossPnl = net,
            InitialRisk = risk,
            Mfe = mfe,
            Mae = mae,
        };
        t.Tags.AddRange(tags.Select(n => new Tag { Name = n }));
        return t;
    }

    [Fact]
    public void Empty_journal_has_empty_summary()
    {
        var s = JournalStats.Summarize([]);
        Assert.Equal(0, s.Trades);
        Assert.Null(s.WinRate);
        Assert.Null(s.Expectancy);
    }

    [Fact]
    public void Summary_counts_money_and_ratios()
    {
        var s = JournalStats.Summarize([T(100, 0, 50), T(-50, 1, 50), T(0, 2), T(200, 3, 100), T(-25, 4)]);
        Assert.Equal(5, s.Trades);
        Assert.Equal(2, s.Wins);
        Assert.Equal(2, s.Losses);
        Assert.Equal(1, s.Breakeven);
        Assert.Equal(0.5m, s.WinRate);
        Assert.Equal(225m, s.NetPnl);
        Assert.Equal(300m, s.GrossProfit);
        Assert.Equal(75m, s.GrossLoss);
        Assert.Equal(4m, s.ProfitFactor);
        Assert.Equal(150m, s.AverageWin);
        Assert.Equal(-37.5m, s.AverageLoss);
        Assert.Equal(45m, s.Expectancy);
        Assert.Equal(3, s.TradesWithRisk);
        Assert.Equal(decimal.Round((2m - 1m + 2m) / 3m, 4), s.ExpectancyR);
        Assert.Equal(TimeSpan.FromHours(2), s.AverageHold);
    }

    [Fact]
    public void Fees_reduce_net_and_turn_a_tiny_winner_into_a_loser()
    {
        var t = T(1);
        t.Fees = 1.5m;
        var s = JournalStats.Summarize([t]);
        Assert.Equal(1, s.Losses);
        Assert.Equal(-0.5m, s.NetPnl);
        Assert.Equal(1.5m, s.Fees);
    }

    [Fact]
    public void Profit_factor_is_null_without_losses() => Assert.Null(JournalStats.Summarize([T(10), T(5, 1)]).ProfitFactor);

    [Fact]
    public void Equity_curve_tracks_peak_and_drawdown_in_close_order()
    {
        var curve = JournalStats.EquityCurve([T(-30, 3), T(100, 0), T(-50, 1), T(20, 2)]);
        Assert.Equal([100m, 50m, 70m, 40m], curve.Select(p => p.Cumulative));
        Assert.Equal([0m, 50m, 30m, 60m], curve.Select(p => p.Drawdown));
        Assert.Equal(60m, JournalStats.Summarize([T(-30, 3), T(100, 0), T(-50, 1), T(20, 2)]).MaxDrawdown);
    }

    [Fact]
    public void Drawdown_from_a_losing_start_counts_from_zero()
    {
        Assert.Equal(30m, JournalStats.Summarize([T(-10), T(-20, 1), T(5, 2)]).MaxDrawdown);
    }

    [Fact]
    public void Streaks_ignore_breakeven_trades()
    {
        var s = JournalStats.Summarize([T(1), T(1, 1), T(0, 2), T(1, 3), T(-1, 4), T(-1, 5)]);
        Assert.Equal(3, s.LongestWinStreak);
        Assert.Equal(2, s.LongestLossStreak);
    }

    [Fact]
    public void Excursion_averages_use_only_trades_that_have_them()
    {
        var s = JournalStats.Summarize([T(50, 0, mfe: 100, mae: 20), T(-10, 1, mfe: 40, mae: 30), T(5, 2)]);
        Assert.Equal(70m, s.AverageMfe);
        Assert.Equal(25m, s.AverageMae);
        Assert.Equal(decimal.Round((0.5m + -0.25m) / 2, 4), s.AverageCapture);
        Assert.Equal(2, s.TradesWithExcursion);
    }

    [Fact]
    public void Weekday_breakdown_is_monday_first_and_uses_open_time_in_the_zone()
    {
        var late = T(10);
        late.OpenedAt = new DateTimeOffset(2026, 7, 5, 23, 30, 0, TimeSpan.Zero); // Sunday UTC, Monday in Belgrade
        late.ClosedAt = late.OpenedAt.AddHours(1);
        var rows = JournalStats.Breakdown([T(5, 1), late, T(-3, 0)], BreakdownBy.Weekday);
        Assert.Equal(["Mon", "Tue", "Sun"], rows.Select(r => r.Key));

        var zone = TimeZoneInfo.CreateCustomTimeZone("plus2", TimeSpan.FromHours(2), "plus2", "plus2");
        var local = JournalStats.Breakdown([late, T(-3, 0)], BreakdownBy.Weekday, zone);
        var monday = Assert.Single(local);
        Assert.Equal(2, monday.Trades);
        Assert.Equal(7m, monday.NetPnl);
    }

    [Fact]
    public void Hour_breakdown_is_sorted_by_hour()
    {
        var a = T(1);
        a.OpenedAt = Monday.AddHours(5);
        var rows = JournalStats.Breakdown([a, T(2)], BreakdownBy.Hour);
        Assert.Equal(["09", "14"], rows.Select(r => r.Key));
    }

    [Fact]
    public void Symbol_breakdown_is_sorted_by_net_pnl()
    {
        var rows = JournalStats.Breakdown([T(5, symbol: "A"), T(50, symbol: "B"), T(-5, symbol: "C"), T(10, symbol: "A")], BreakdownBy.Symbol);
        Assert.Equal(["B", "A", "C"], rows.Select(r => r.Key));
        Assert.Equal(2, rows[1].Trades);
        Assert.Equal(1m, rows[1].WinRate);
    }

    [Fact]
    public void Tag_breakdown_counts_a_trade_in_each_tag_and_untagged_last()
    {
        var rows = JournalStats.Breakdown([T(10, tags: ["a", "b"]), T(-5, tags: ["b"]), T(3)], BreakdownBy.Tag);
        Assert.Equal(["a", "b", "(untagged)"], rows.Select(r => r.Key));
        Assert.Equal(2, rows[1].Trades);
    }

    [Fact]
    public void R_distribution_clamps_tails_into_the_end_buckets()
    {
        var dist = JournalStats.RDistribution([T(-500, risk: 100), T(50, risk: 100), T(1000, risk: 100), T(5)]);
        Assert.Equal(12, dist.Count);
        Assert.Equal(1, dist.First().Count);
        Assert.Equal(1, dist.Last().Count);
        Assert.Equal(1, dist.Single(d => d.From == 0.5m).Count);
        Assert.Equal(3, dist.Sum(d => d.Count));
    }

    [Fact]
    public void Stats_do_not_depend_on_input_order()
    {
        var trades = DemoJournal.Generate(60);
        var a = JournalStats.Summarize(trades);
        var b = JournalStats.Summarize(trades.Reverse());
        Assert.Equal(a, b);
    }
}
