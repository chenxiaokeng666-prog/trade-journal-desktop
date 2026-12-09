using TradeJournal.Core.Domain;

namespace TradeJournal.Core.Stats;

/// <summary>Headline numbers for a set of closed trades.</summary>
public sealed record Summary
{
    public int Trades { get; init; }
    public int Wins { get; init; }
    public int Losses { get; init; }
    public int Breakeven { get; init; }

    /// <summary>Wins / (wins + losses); breakeven trades are left out. Null with no decided trades.</summary>
    public decimal? WinRate { get; init; }

    public decimal NetPnl { get; init; }
    public decimal GrossProfit { get; init; }
    public decimal GrossLoss { get; init; }
    public decimal Fees { get; init; }

    /// <summary>Gross profit / gross loss (both from net P&amp;L per trade). Null when there are no losses.</summary>
    public decimal? ProfitFactor { get; init; }

    public decimal? AverageWin { get; init; }
    public decimal? AverageLoss { get; init; }

    /// <summary>Average net P&amp;L per trade.</summary>
    public decimal? Expectancy { get; init; }

    /// <summary>Average R over the trades that have an initial risk.</summary>
    public decimal? ExpectancyR { get; init; }

    /// <summary>How many trades the R numbers are based on.</summary>
    public int TradesWithRisk { get; init; }

    /// <summary>Largest peak-to-trough fall of the cumulative net P&amp;L, as a positive number.</summary>
    public decimal MaxDrawdown { get; init; }

    public int LongestWinStreak { get; init; }
    public int LongestLossStreak { get; init; }

    public decimal? AverageMfe { get; init; }
    public decimal? AverageMae { get; init; }

    /// <summary>
    /// Average share of MFE kept at exit, over <b>winning</b> trades with MFE. Losers are left out: a loser's ratio
    /// says nothing about exit quality and a tiny MFE makes it explode.
    /// </summary>
    public decimal? AverageCapture { get; init; }

    public int TradesWithExcursion { get; init; }
    public TimeSpan? AverageHold { get; init; }
}

/// <summary>One point of the equity curve, after a trade closed.</summary>
public sealed record EquityPoint(DateTimeOffset Time, decimal Cumulative, decimal Drawdown, Guid TradeId);

/// <summary>Stats for one bucket of a breakdown (a symbol, a weekday, an hour, a tag).</summary>
public sealed record BreakdownRow(string Key, int Trades, decimal NetPnl, decimal? WinRate, decimal? ExpectancyR);

public enum BreakdownBy
{
    Symbol,
    Weekday,
    Hour,
    Tag,
    Side,
}

/// <summary>Pure statistics over closed trades. All functions are deterministic and order-independent.</summary>
public static class JournalStats
{
    public static Summary Summarize(IEnumerable<Trade> trades)
    {
        ArgumentNullException.ThrowIfNull(trades);
        var list = trades.OrderBy(t => t.ClosedAt).ThenBy(t => t.Id).ToList();
        if (list.Count == 0)
        {
            return new Summary();
        }

        var wins = list.Where(t => t.Outcome == TradeOutcome.Win).ToList();
        var losses = list.Where(t => t.Outcome == TradeOutcome.Loss).ToList();
        var grossProfit = wins.Sum(t => t.NetPnl);
        var grossLoss = -losses.Sum(t => t.NetPnl);
        var withR = list.Where(t => t.RMultiple.HasValue).ToList();
        var withMfe = list.Where(t => t.Mfe.HasValue).ToList();
        var withMae = list.Where(t => t.Mae.HasValue).ToList();
        var withCapture = list.Where(t => t.Capture.HasValue && t.Outcome == TradeOutcome.Win).ToList();
        var decided = wins.Count + losses.Count;
        var (winStreak, lossStreak) = Streaks(list);

        return new Summary
        {
            Trades = list.Count,
            Wins = wins.Count,
            Losses = losses.Count,
            Breakeven = list.Count - decided,
            WinRate = decided == 0 ? null : Round((decimal)wins.Count / decided),
            NetPnl = list.Sum(t => t.NetPnl),
            GrossProfit = grossProfit,
            GrossLoss = grossLoss,
            Fees = list.Sum(t => t.Fees),
            ProfitFactor = grossLoss == 0 ? null : Round(grossProfit / grossLoss),
            AverageWin = wins.Count == 0 ? null : Round(grossProfit / wins.Count),
            AverageLoss = losses.Count == 0 ? null : Round(-grossLoss / losses.Count),
            Expectancy = Round(list.Sum(t => t.NetPnl) / list.Count),
            ExpectancyR = withR.Count == 0 ? null : Round(withR.Sum(t => t.RMultiple!.Value) / withR.Count),
            TradesWithRisk = withR.Count,
            MaxDrawdown = EquityCurve(list).Select(p => p.Drawdown).DefaultIfEmpty(0).Max(),
            LongestWinStreak = winStreak,
            LongestLossStreak = lossStreak,
            AverageMfe = withMfe.Count == 0 ? null : Round(withMfe.Average(t => t.Mfe!.Value)),
            AverageMae = withMae.Count == 0 ? null : Round(withMae.Average(t => t.Mae!.Value)),
            AverageCapture = withCapture.Count == 0 ? null : Round(withCapture.Average(t => t.Capture!.Value)),
            TradesWithExcursion = list.Count(t => t.Mfe.HasValue || t.Mae.HasValue),
            AverageHold = TimeSpan.FromTicks((long)list.Average(t => t.Duration.Ticks)),
        };
    }

    /// <summary>Cumulative net P&amp;L after each trade (by close time) and the drawdown from the running peak.</summary>
    public static IReadOnlyList<EquityPoint> EquityCurve(IEnumerable<Trade> trades)
    {
        ArgumentNullException.ThrowIfNull(trades);
        var points = new List<EquityPoint>();
        decimal cumulative = 0, peak = 0;
        foreach (var t in trades.OrderBy(t => t.ClosedAt).ThenBy(t => t.Id))
        {
            cumulative += t.NetPnl;
            peak = Math.Max(peak, cumulative);
            points.Add(new EquityPoint(t.ClosedAt, cumulative, peak - cumulative, t.Id));
        }

        return points;
    }

    /// <summary>
    /// Groups trades and summarises each group. Weekday and hour use the trade's <b>open</b> time in
    /// <paramref name="zone"/> (UTC when null): the decision was made then. Trades with several tags count in each tag.
    /// </summary>
    public static IReadOnlyList<BreakdownRow> Breakdown(IEnumerable<Trade> trades, BreakdownBy by, TimeZoneInfo? zone = null)
    {
        ArgumentNullException.ThrowIfNull(trades);
        zone ??= TimeZoneInfo.Utc;
        var keyed = by switch
        {
            BreakdownBy.Symbol => trades.Select(t => (Key: t.Symbol, Order: 0, Trade: t)),
            BreakdownBy.Side => trades.Select(t => (Key: t.Side.ToString(), Order: (int)t.Side, Trade: t)),
            BreakdownBy.Weekday => trades.Select(t =>
            {
                var day = TimeZoneInfo.ConvertTime(t.OpenedAt, zone).DayOfWeek;
                return (Key: day.ToString()[..3], Order: ((int)day + 6) % 7, Trade: t);
            }),
            BreakdownBy.Hour => trades.Select(t =>
            {
                var hour = TimeZoneInfo.ConvertTime(t.OpenedAt, zone).Hour;
                return (Key: hour.ToString("00", System.Globalization.CultureInfo.InvariantCulture), Order: hour, Trade: t);
            }),
            BreakdownBy.Tag => trades.SelectMany(t => t.Tags.Count == 0
                ? [(Key: "(untagged)", Order: 1, Trade: t)]
                : t.Tags.Select(tag => (Key: tag.Name, Order: 0, Trade: t))),
            _ => throw new ArgumentOutOfRangeException(nameof(by)),
        };

        var rows = keyed
            .GroupBy(x => (x.Key, x.Order))
            .Select(g =>
            {
                var s = Summarize(g.Select(x => x.Trade));
                return (g.Key.Order, Row: new BreakdownRow(g.Key.Key, s.Trades, s.NetPnl, s.WinRate, s.ExpectancyR));
            });

        rows = by is BreakdownBy.Weekday or BreakdownBy.Hour or BreakdownBy.Side
            ? rows.OrderBy(r => r.Order)
            : rows.OrderBy(r => r.Order).ThenByDescending(r => r.Row.NetPnl).ThenBy(r => r.Row.Key, StringComparer.Ordinal);
        return rows.Select(r => r.Row).ToList();
    }

    /// <summary>Histogram of R multiples in buckets of <paramref name="width"/> R, from ≤ -3R to ≥ +3R by default.</summary>
    public static IReadOnlyList<(decimal From, int Count)> RDistribution(IEnumerable<Trade> trades, decimal width = 0.5m, decimal clamp = 3m)
    {
        ArgumentNullException.ThrowIfNull(trades);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);

        var buckets = new SortedDictionary<decimal, int>();
        for (var b = -clamp; b < clamp; b += width)
        {
            buckets[b] = 0;
        }

        foreach (var r in trades.Select(t => t.RMultiple).OfType<decimal>())
        {
            var c = Math.Clamp(r, -clamp, clamp - (width / 1000));
            var from = Math.Floor(c / width) * width;
            buckets[from] = buckets.GetValueOrDefault(from) + 1;
        }

        return buckets.Select(kv => (kv.Key, kv.Value)).ToList();
    }

    private static (int Win, int Loss) Streaks(IEnumerable<Trade> ordered)
    {
        int bestWin = 0, bestLoss = 0, win = 0, loss = 0;
        foreach (var t in ordered)
        {
            switch (t.Outcome)
            {
                case TradeOutcome.Win:
                    win++;
                    loss = 0;
                    break;
                case TradeOutcome.Loss:
                    loss++;
                    win = 0;
                    break;
                default:
                    break;
            }

            bestWin = Math.Max(bestWin, win);
            bestLoss = Math.Max(bestLoss, loss);
        }

        return (bestWin, bestLoss);
    }

    private static decimal Round(decimal v) => decimal.Round(v, 4);
}
