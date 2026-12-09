using Microsoft.EntityFrameworkCore;
using TradeJournal.Core.Demo;
using TradeJournal.Core.Domain;
using TradeJournal.Core.Stats;

namespace TradeJournal.Data.Tests;

public class RepositoryTests
{
    [Fact]
    public async Task Migrations_create_the_schema()
    {
        await using var j = await TempJournal.CreateAsync();
        await using var ctx = j.Database.CreateContext();
        Assert.Empty(await ctx.Database.GetPendingMigrationsAsync());
        Assert.Contains("20261209184931_InitialCreate", await ctx.Database.GetAppliedMigrationsAsync());
    }

    [Fact]
    public async Task Round_trip_keeps_decimals_exact_and_times_with_offset()
    {
        await using var j = await TempJournal.CreateAsync();
        var t = new Trade
        {
            Source = "s",
            ExternalId = "1",
            Symbol = "BTCUSDT",
            Side = TradeSide.Short,
            OpenedAt = new DateTimeOffset(2026, 7, 1, 9, 0, 0, 123, TimeSpan.Zero),
            ClosedAt = new DateTimeOffset(2026, 7, 1, 10, 0, 0, TimeSpan.Zero),
            Quantity = 0.00012345m,
            EntryPrice = 64210.123456m,
            ExitPrice = 64000.5m,
            GrossPnl = 0.0258765432m,
            Fees = 0.0000001m,
            InitialRisk = 12.34m,
            Mfe = 1.5m,
            Mae = 0.25m,
            Notes = "ok",
        };
        await j.Trades.AddAsync([t]);
        var back = Assert.Single(await j.Trades.QueryAsync(TradeFilter.All));
        Assert.Equal(t.GrossPnl, back.GrossPnl);
        Assert.Equal(t.Quantity, back.Quantity);
        Assert.Equal(t.EntryPrice, back.EntryPrice);
        Assert.Equal(t.OpenedAt, back.OpenedAt);
        Assert.Equal(TradeSide.Short, back.Side);
        Assert.Equal(t.RMultiple, back.RMultiple);
    }

    [Fact]
    public async Task Importing_twice_skips_duplicates_and_shares_tags()
    {
        await using var j = await TempJournal.CreateAsync();
        var first = await j.Trades.AddAsync(DemoJournal.Generate(40));
        Assert.Equal(new AddResult(40, 0), first);
        var second = await j.Trades.AddAsync(DemoJournal.Generate(40));
        Assert.Equal(new AddResult(0, 40), second);
        Assert.Equal(40, (await j.Trades.QueryAsync(TradeFilter.All)).Count);

        var tags = await j.Trades.TagNamesAsync();
        Assert.Equal(tags.Count, tags.Distinct().Count());
        Assert.Contains("breakout", tags);
    }

    [Fact]
    public async Task Duplicates_inside_one_batch_are_counted()
    {
        await using var j = await TempJournal.CreateAsync();
        var a = DemoJournal.Generate(1)[0];
        var b = DemoJournal.Generate(1)[0];
        Assert.Equal(new AddResult(1, 1), await j.Trades.AddAsync([a, b]));
    }

    [Fact]
    public async Task Filters_by_date_symbol_side_tag_and_search()
    {
        await using var j = await TempJournal.CreateAsync();
        var all = DemoJournal.Generate(120);
        await j.Trades.AddAsync(all);
        var mid = all[60].ClosedAt;

        Assert.Equal(all.Count(t => t.ClosedAt >= mid), (await j.Trades.QueryAsync(new TradeFilter { From = mid })).Count);
        Assert.Equal(all.Count(t => t.ClosedAt < mid), (await j.Trades.QueryAsync(new TradeFilter { To = mid })).Count);
        Assert.Equal(all.Count(t => t.Symbol == "ETHUSDT"), (await j.Trades.QueryAsync(new TradeFilter { Symbol = "ethusdt" })).Count);
        Assert.Equal(all.Count(t => t.Side == TradeSide.Short), (await j.Trades.QueryAsync(new TradeFilter { Side = TradeSide.Short })).Count);
        Assert.Equal(all.Count(t => t.Tags.Any(x => x.Name == "pullback")), (await j.Trades.QueryAsync(new TradeFilter { Tag = " Pullback " })).Count);
        Assert.Equal(all.Count(t => t.Symbol.Contains("SOL", StringComparison.Ordinal)), (await j.Trades.QueryAsync(new TradeFilter { Search = "sol" })).Count);

        var newestFirst = await j.Trades.QueryAsync(TradeFilter.All);
        Assert.True(newestFirst[0].ClosedAt >= newestFirst[^1].ClosedAt);
    }

    [Fact]
    public async Task Stats_from_the_database_match_stats_in_memory()
    {
        await using var j = await TempJournal.CreateAsync();
        var all = DemoJournal.Generate(150);
        await j.Trades.AddAsync(all);
        var loaded = await j.Trades.QueryAsync(TradeFilter.All);
        var a = JournalStats.Summarize(all);
        var b = JournalStats.Summarize(loaded);
        Assert.Equal(a.NetPnl, b.NetPnl);
        Assert.Equal(a.ExpectancyR, b.ExpectancyR);
        Assert.Equal(a.MaxDrawdown, b.MaxDrawdown);
    }

    [Fact]
    public async Task Journal_fields_update_and_unused_tags_disappear()
    {
        await using var j = await TempJournal.CreateAsync();
        var t = DemoJournal.Generate(1)[0];
        await j.Trades.AddAsync([t]);
        var oldTag = t.Tags[0].Name;

        await j.Trades.UpdateJournalFieldsAsync(t.Id, "  waited for the retest  ", 80m, 200m, 30m, ["Patience", "patience", " a+ setup "]);
        var back = await j.Trades.GetAsync(t.Id);
        Assert.NotNull(back);
        Assert.Equal("waited for the retest", back.Notes);
        Assert.Equal(80m, back.InitialRisk);
        Assert.Equal(["a+ setup", "patience"], back.Tags.Select(x => x.Name).Order());
        Assert.DoesNotContain(oldTag, await j.Trades.TagNamesAsync());
    }

    [Fact]
    public async Task Negative_risk_is_refused()
    {
        await using var j = await TempJournal.CreateAsync();
        var t = DemoJournal.Generate(1)[0];
        await j.Trades.AddAsync([t]);
        await Assert.ThrowsAsync<ArgumentException>(() => j.Trades.UpdateJournalFieldsAsync(t.Id, null, -1m, null, null, []));
    }

    [Fact]
    public async Task Updating_a_missing_trade_throws()
    {
        await using var j = await TempJournal.CreateAsync();
        await Assert.ThrowsAsync<KeyNotFoundException>(() => j.Trades.UpdateJournalFieldsAsync(Guid.NewGuid(), null, null, null, null, []));
    }

    [Fact]
    public async Task Delete_removes_trade_and_its_orphan_tags()
    {
        await using var j = await TempJournal.CreateAsync();
        var t = DemoJournal.Generate(1)[0];
        await j.Trades.AddAsync([t]);
        Assert.True(await j.Trades.DeleteAsync(t.Id));
        Assert.False(await j.Trades.DeleteAsync(t.Id));
        Assert.Empty(await j.Trades.TagNamesAsync());
    }

    [Fact]
    public async Task Symbols_are_distinct_and_sorted()
    {
        await using var j = await TempJournal.CreateAsync();
        await j.Trades.AddAsync(DemoJournal.Generate(60));
        var symbols = await j.Trades.SymbolsAsync();
        Assert.Equal(symbols.Order(StringComparer.Ordinal), symbols);
        Assert.Equal(symbols.Count, symbols.Distinct().Count());
    }
}
