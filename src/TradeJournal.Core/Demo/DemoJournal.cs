using TradeJournal.Core.Domain;

namespace TradeJournal.Core.Demo;

/// <summary>
/// Deterministic sample journal for screenshots, tests and the app's "--demo" mode. The trades are invented:
/// a random walk with a small positive drift, not anybody's results.
/// </summary>
public static class DemoJournal
{
    private static readonly string[] Symbols = ["BTCUSDT", "ETHUSDT", "SOLUSDT", "XRPUSDT", "DOGEUSDT"];
    private static readonly decimal[] Prices = [96_000m, 3_400m, 210m, 2.3m, 0.38m];
    private static readonly string[] Setups = ["breakout", "pullback", "range fade", "news", "trend continuation"];
    private static readonly string[] Mistakes = ["fomo", "moved stop", "early exit", "oversized"];

    public static IReadOnlyList<Trade> Generate(int count = 180, int seed = 7, DateTimeOffset? start = null)
    {
#pragma warning disable CA5394 // Not security relevant: fixed seed so the sample is identical on every machine.
        var rng = new Random(seed);
        var time = start ?? new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
        var trades = new List<Trade>(count);
        for (var i = 0; i < count; i++)
        {
            time = time.AddHours(4 + (rng.NextDouble() * 20));
            var s = rng.Next(Symbols.Length);
            var side = rng.NextDouble() < 0.55 ? TradeSide.Long : TradeSide.Short;
            var entry = Prices[s] * (decimal)(0.9 + (rng.NextDouble() * 0.2));
            var risk = Math.Round((decimal)(50 + (rng.NextDouble() * 100)), 2);
            var stopDistance = entry * (decimal)(0.004 + (rng.NextDouble() * 0.01));
            var qty = Math.Round(risk / stopDistance, 6);

            // Outcome in R: losers mostly near -1R, winners spread out with a fat right tail.
            var win = rng.NextDouble() < 0.47;
            var r = win ? 0.3 + (Math.Pow(rng.NextDouble(), 1.6) * 3.5) : -(0.6 + (rng.NextDouble() * 0.5));
            var direction = side == TradeSide.Long ? 1m : -1m;
            var exit = entry + (direction * (decimal)r * stopDistance);
            var gross = Math.Round((exit - entry) * qty * direction, 2);
            var fees = Math.Round(entry * qty * 0.0008m, 2);
            var mfe = Math.Round(Math.Max(0, (decimal)r * risk) + (risk * (decimal)(rng.NextDouble() * 0.8)), 2);
            var mae = Math.Round(Math.Min(risk, risk * (decimal)(win ? rng.NextDouble() * 0.7 : 0.6 + (rng.NextDouble() * 0.4))), 2);
            var opened = time;
            time = time.AddMinutes(15 + (rng.NextDouble() * 600));

            var trade = new Trade
            {
                Source = "demo",
                ExternalId = FormattableString.Invariant($"demo-{seed}-{i:0000}"),
                Symbol = Symbols[s],
                Side = side,
                OpenedAt = opened,
                ClosedAt = time,
                Quantity = qty,
                EntryPrice = Math.Round(entry, 4),
                ExitPrice = Math.Round(exit, 4),
                GrossPnl = gross,
                Fees = fees,
                InitialRisk = risk,
                Mfe = mfe,
                Mae = mae,
            };
            trade.Tags.Add(new Tag { Name = Setups[rng.Next(Setups.Length)] });
            if (!win && rng.NextDouble() < 0.35)
            {
                trade.Tags.Add(new Tag { Name = Mistakes[rng.Next(Mistakes.Length)] });
            }

            trades.Add(trade);
        }
#pragma warning restore CA5394

        return trades;
    }
}
