using System.Net;
using System.Web;
using TradeJournal.Core.Domain;

namespace TradeJournal.Exchanges.Tests;

public class ExchangeTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 20, 0, 0, 0, TimeSpan.Zero);
    private static readonly ExchangeCredentials Key = new("test-key-123456", "test-secret");

    [Fact]
    public void Hmac_matches_a_known_vector() =>
        Assert.Equal("f7bc83f430538424b13298e6aa6fb143ef4d59a14946175997479dbc2d1a3cd8", Signing.HmacHex("key", "The quick brown fox jumps over the lazy dog"));

    [Fact]
    public void Bybit_signature_covers_timestamp_key_window_and_query() =>
        Assert.Equal(Signing.HmacHex("s", "1700000000000k10000a=1&b=2"), Signing.Bybit("s", 1700000000000, "k", 10000, "a=1&b=2"));

    [Fact]
    public void Credentials_never_print_the_secret()
    {
        var text = Key.ToString();
        Assert.DoesNotContain("test-secret", text, StringComparison.Ordinal);
        Assert.DoesNotContain("123456", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Windows_split_into_seven_day_pieces()
    {
        var w = TimeWindows.Split(Now.AddDays(-20), Now, TimeSpan.FromDays(7)).ToList();
        Assert.Equal(3, w.Count);
        Assert.Equal(Now, w[^1].End);
        Assert.Equal(TimeSpan.FromDays(6), w[^1].End - w[^1].Start);
    }

    [Fact]
    public async Task Secret_store_round_trips_credentials()
    {
        var store = new InMemorySecretStore();
        await store.SaveCredentialsAsync("bybit", Key);
        Assert.Equal(Key, await store.LoadCredentialsAsync("bybit"));
        await store.DeleteAsync("exchange-bybit");
        Assert.Null(await store.LoadCredentialsAsync("bybit"));
    }

    [Fact]
    public async Task Bybit_pages_with_cursor_signs_every_request_and_maps_rows()
    {
        var calls = 0;
        var handler = new FakeHandler(req =>
        {
            calls++;
            var q = HttpUtility.ParseQueryString(req.RequestUri!.Query);
            var hasCursor = q["cursor"] is not null;
            var body = hasCursor || q["startTime"] != Now.AddDays(-7).ToUnixTimeMilliseconds().ToString(System.Globalization.CultureInfo.InvariantCulture)
                ? """{"retCode":0,"retMsg":"OK","result":{"list":[],"nextPageCursor":""}}"""
                : """{"retCode":0,"retMsg":"OK","result":{"list":[{"symbol":"BTCUSDT","orderId":"o1","side":"Sell","qty":"0.5","avgEntryPrice":"60000","avgExitPrice":"61000","closedPnl":"499","openFee":"0.4","closeFee":"0.6","createdTime":"1784400000000","updatedTime":"1784403600000"},{"symbol":"ETHUSDT","orderId":"o2","side":"Buy","qty":"1","avgEntryPrice":"3000","avgExitPrice":"3100","closedPnl":"-101","openFee":"0.5","closeFee":"0.5","createdTime":"1784400000000","updatedTime":"1784403600000"}],"nextPageCursor":"page2"}}""";
            return (HttpStatusCode.OK, body);
        });
        var bybit = new BybitHistory(FakeHandler.Client(handler, BybitHistory.DefaultBaseUrl), Key, new FixedClock(Now));
        var trades = await bybit.ClosedTradesAsync(Now.AddDays(-7), Now, []);

        Assert.Equal(2, calls);
        Assert.Equal(2, trades.Count);
        var btc = trades[0];
        Assert.Equal(TradeSide.Long, btc.Side);
        Assert.Equal(500m, btc.GrossPnl);
        Assert.Equal(499m, btc.NetPnl);
        Assert.Equal("bybit-api", btc.Source);
        Assert.Equal(TradeSide.Short, trades[1].Side);

        var first = handler.Requests[0];
        Assert.Equal("/v5/position/closed-pnl", first.RequestUri!.AbsolutePath);
        var query = first.RequestUri.Query.TrimStart('?');
        var ts = first.Headers.GetValues("X-BAPI-TIMESTAMP").Single();
        Assert.Equal(Now.ToUnixTimeMilliseconds().ToString(System.Globalization.CultureInfo.InvariantCulture), ts);
        Assert.Equal(Signing.Bybit("test-secret", Now.ToUnixTimeMilliseconds(), Key.ApiKey, 10000, query), first.Headers.GetValues("X-BAPI-SIGN").Single());
        Assert.Equal("cursor=page2", handler.Requests[1].RequestUri!.Query.Split('&').Last());
    }

    [Fact]
    public async Task Bybit_symbol_filter_and_error_codes()
    {
        var handler = new FakeHandler(_ => (HttpStatusCode.OK, """{"retCode":10003,"retMsg":"API key is invalid.","result":null}"""));
        var bybit = new BybitHistory(FakeHandler.Client(handler, BybitHistory.DefaultBaseUrl), Key, new FixedClock(Now));
        var ex = await Assert.ThrowsAsync<ExchangeException>(() => bybit.ClosedTradesAsync(Now.AddDays(-1), Now, ["BTCUSDT"]));
        Assert.Contains("10003", ex.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("test-secret", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Http_errors_become_exchange_exceptions()
    {
        var handler = new FakeHandler(_ => (HttpStatusCode.Forbidden, "{}"));
        var binance = new BinanceHistory(FakeHandler.Client(handler, BinanceHistory.DefaultBaseUrl), Key, new FixedClock(Now));
        var ex = await Assert.ThrowsAsync<ExchangeException>(() => binance.ClosedTradesAsync(Now.AddDays(-1), Now, ["BTCUSDT"]));
        Assert.Contains("403", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Binance_needs_a_symbol() =>
        await Assert.ThrowsAsync<ExchangeException>(() =>
            new BinanceHistory(new HttpClient(), Key).ClosedTradesAsync(Now.AddDays(-1), Now, []));

    [Fact]
    public async Task Binance_signs_with_query_and_builds_trades_from_fills()
    {
        var handler = new FakeHandler(req =>
        {
            var q = HttpUtility.ParseQueryString(req.RequestUri!.Query);
            var start = long.Parse(q["startTime"]!, System.Globalization.CultureInfo.InvariantCulture);
            if (start != Now.AddDays(-2).ToUnixTimeMilliseconds())
            {
                return (HttpStatusCode.OK, "[]");
            }

            var t0 = Now.AddDays(-1).ToUnixTimeMilliseconds();
            return (HttpStatusCode.OK, $$"""
                [{"id":1,"symbol":"SOLUSDT","buyer":true,"price":"150","qty":"10","commission":"0.6","commissionAsset":"USDT","time":{{t0}}},
                 {"id":2,"symbol":"SOLUSDT","buyer":false,"price":"155","qty":"10","commission":"0.0012","commissionAsset":"BNB","time":{{t0 + 60000}}}]
                """);
        });
        var binance = new BinanceHistory(FakeHandler.Client(handler, BinanceHistory.DefaultBaseUrl), Key, new FixedClock(Now));
        var progress = new List<ImportProgress>();
        var trades = await binance.ClosedTradesAsync(Now.AddDays(-2), Now, ["solusdt"], new SyncProgress(progress));

        var t = Assert.Single(trades);
        Assert.Equal(50m, t.GrossPnl);
        Assert.Equal(0.6m, t.Fees);
        Assert.Equal("binance-api", t.Source);
        Assert.Single(progress);

        var req = handler.Requests[0];
        var full = req.RequestUri!.Query.TrimStart('?');
        var idx = full.LastIndexOf("&signature=", StringComparison.Ordinal);
        Assert.Equal(Signing.Binance("test-secret", full[..idx]), full[(idx + 11)..]);
        Assert.Equal(Key.ApiKey, req.Headers.GetValues("X-MBX-APIKEY").Single());
        Assert.Contains("symbol=SOLUSDT", full, StringComparison.Ordinal);
    }

    private sealed class SyncProgress(List<ImportProgress> sink) : IProgress<ImportProgress>
    {
        public void Report(ImportProgress value) => sink.Add(value);
    }
}
