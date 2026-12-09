using TradeJournal.Core.Domain;

namespace TradeJournal.Core.Tests;

public class PositionBuilderTests
{
    private static readonly DateTimeOffset T0 = new(2026, 7, 1, 0, 0, 0, TimeSpan.Zero);

    private static Fill F(int minute, FillSide side, decimal qty, decimal price, decimal fee = 0, string sym = "BTCUSDT") =>
        new(T0.AddMinutes(minute), sym, side, qty, price, fee, minute.ToString(System.Globalization.CultureInfo.InvariantCulture));

    [Fact]
    public void Simple_long_round_trip()
    {
        var trades = PositionBuilder.Build("t", [F(0, FillSide.Buy, 1, 100, 0.1m), F(10, FillSide.Sell, 1, 110, 0.11m)]);
        var t = Assert.Single(trades);
        Assert.Equal(TradeSide.Long, t.Side);
        Assert.Equal(10m, t.GrossPnl);
        Assert.Equal(0.21m, t.Fees);
        Assert.Equal(9.79m, t.NetPnl);
        Assert.Equal(T0, t.OpenedAt);
        Assert.Equal(T0.AddMinutes(10), t.ClosedAt);
    }

    [Fact]
    public void Scale_in_uses_average_cost_and_partial_exits_average_the_exit_price()
    {
        var trades = PositionBuilder.Build("t",
        [
            F(0, FillSide.Buy, 1, 100), F(1, FillSide.Buy, 1, 90), // avg 95
            F(2, FillSide.Sell, 0.5m, 100), F(3, FillSide.Sell, 1.5m, 104),
        ]);
        var t = Assert.Single(trades);
        Assert.Equal(95m, t.EntryPrice);
        Assert.Equal(103m, t.ExitPrice);
        Assert.Equal(2m, t.Quantity);
        Assert.Equal((5m * 0.5m) + (9m * 1.5m), t.GrossPnl);
    }

    [Fact]
    public void Short_profit_is_positive_when_price_falls()
    {
        var t = Assert.Single(PositionBuilder.Build("t", [F(0, FillSide.Sell, 2, 50), F(5, FillSide.Buy, 2, 45)]));
        Assert.Equal(TradeSide.Short, t.Side);
        Assert.Equal(10m, t.GrossPnl);
    }

    [Fact]
    public void Flip_closes_the_trade_and_opens_the_next_with_the_remainder_and_its_share_of_the_fee()
    {
        var builder = new PositionBuilder("t");
        Assert.Empty(builder.Add(F(0, FillSide.Buy, 1, 100, 0.1m)));
        var closed = builder.Add(F(1, FillSide.Sell, 3, 120, 0.3m));
        var first = Assert.Single(closed);
        Assert.Equal(20m, first.GrossPnl);
        Assert.Equal(0.2m, first.Fees);
        Assert.Contains("BTCUSDT", builder.OpenSymbols);

        var second = Assert.Single(builder.Add(F(2, FillSide.Buy, 2, 110, 0.2m)));
        Assert.Equal(TradeSide.Short, second.Side);
        Assert.Equal(20m, second.GrossPnl);
        Assert.Equal(0.4m, second.Fees);
        Assert.Equal(T0.AddMinutes(1), second.OpenedAt);
        Assert.Empty(builder.OpenSymbols);
    }

    [Fact]
    public void Symbols_are_tracked_independently()
    {
        var trades = PositionBuilder.Build("t",
        [
            F(0, FillSide.Buy, 1, 100, sym: "A"), F(1, FillSide.Sell, 1, 10, sym: "B"),
            F(2, FillSide.Sell, 1, 101, sym: "A"), F(3, FillSide.Buy, 1, 9, sym: "B"),
        ]);
        Assert.Equal(2, trades.Count);
        Assert.All(trades, t => Assert.Equal(1m, t.GrossPnl));
    }

    [Fact]
    public void Unordered_fills_are_sorted_by_time()
    {
        var t = Assert.Single(PositionBuilder.Build("t", [F(5, FillSide.Sell, 1, 110), F(0, FillSide.Buy, 1, 100)]));
        Assert.Equal(TradeSide.Long, t.Side);
    }

    [Fact]
    public void External_id_is_stable_across_runs_and_differs_between_trades()
    {
        Fill[] fills = [F(0, FillSide.Buy, 1, 100), F(1, FillSide.Sell, 1, 101), F(2, FillSide.Buy, 1, 100), F(3, FillSide.Sell, 1, 99)];
        var a = PositionBuilder.Build("t", fills);
        var b = PositionBuilder.Build("t", fills);
        Assert.Equal(a.Select(x => x.ExternalId), b.Select(x => x.ExternalId));
        Assert.NotEqual(a[0].ExternalId, a[1].ExternalId);
    }

    [Fact]
    public void Zero_quantity_is_rejected() =>
        Assert.Throws<ArgumentException>(() => new PositionBuilder("t").Add(F(0, FillSide.Buy, 0, 1)));

    [Fact]
    public void Gross_pnl_equals_sum_of_price_moves_for_random_fill_sequences()
    {
        // Property: when every position ends flat, total gross P&L equals Σ(sell notional) - Σ(buy notional).
        var rng = new Random(42);
        for (var run = 0; run < 200; run++)
        {
            var fills = new List<Fill>();
            decimal net = 0;
            for (var i = 0; i < 12; i++)
            {
                var qty = rng.Next(1, 5);
                var side = rng.Next(2) == 0 ? FillSide.Buy : FillSide.Sell;
                fills.Add(F(i, side, qty, rng.Next(90, 111)));
                net += side == FillSide.Buy ? qty : -qty;
            }

            if (net != 0)
            {
                fills.Add(F(99, net > 0 ? FillSide.Sell : FillSide.Buy, Math.Abs(net), 100));
            }

            var trades = PositionBuilder.Build("p", fills);
            var cash = fills.Sum(f => (f.Side == FillSide.Sell ? 1 : -1) * f.Quantity * f.Price);
            Assert.Equal(cash, trades.Sum(t => t.GrossPnl), 6);
        }
    }
}
