using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using TradeJournal.Core.Domain;

namespace TradeJournal.Exchanges;

/// <summary>
/// Binance USDⓈ-M <c>GET /fapi/v1/userTrades</c>: fills per symbol (the endpoint needs a symbol), rebuilt into round
/// trips with <see cref="PositionBuilder"/>. Needs a key with "Enable Reading" only.
/// </summary>
public sealed class BinanceHistory(HttpClient http, ExchangeCredentials credentials, TimeProvider? clock = null) : IExchangeHistory
{
    public const string DefaultBaseUrl = "https://fapi.binance.com";
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    public string Exchange => "binance";

    public async Task<IReadOnlyList<Trade>> ClosedTradesAsync(DateTimeOffset since, DateTimeOffset until, IReadOnlyList<string> symbols, IProgress<ImportProgress>? progress = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(symbols);
        if (symbols.Count == 0)
        {
            throw new ExchangeException("Binance needs at least one symbol, for example BTCUSDT.");
        }

        var fills = new List<Fill>();
        var builder = new PositionBuilder("binance-api");
        var trades = new List<Trade>();
        foreach (var symbol in symbols.Select(s => s.Trim().ToUpperInvariant()).Distinct())
        {
            foreach (var (start, end) in TimeWindows.Split(since, until, TimeSpan.FromDays(7)))
            {
                progress?.Report(new ImportProgress(start, end, trades.Count));
                long? fromId = null;
                while (true)
                {
                    var page = await GetAsync(symbol, start, end, fromId, ct).ConfigureAwait(false);
                    fills.AddRange(page.Select(ToFill));
                    if (page.Count < 1000)
                    {
                        break;
                    }

                    fromId = page[^1].Id + 1;
                }
            }
        }

        foreach (var fill in fills.OrderBy(f => f.Time))
        {
            trades.AddRange(builder.Add(fill));
        }

        return trades;
    }

    internal static Fill ToFill(BinanceUserTrade t) => new(
        DateTimeOffset.FromUnixTimeMilliseconds(t.Time),
        t.Symbol,
        t.Buyer ? FillSide.Buy : FillSide.Sell,
        t.Qty,
        t.Price,

        // A commission in BNB cannot be valued here; only quote-asset fees are counted.
        t.CommissionAsset.Equals("BNB", StringComparison.OrdinalIgnoreCase) ? 0m : Math.Abs(t.Commission),
        t.Id.ToString(CultureInfo.InvariantCulture));

    private async Task<List<BinanceUserTrade>> GetAsync(string symbol, DateTimeOffset start, DateTimeOffset end, long? fromId, CancellationToken ct)
    {
        var parameters = new List<KeyValuePair<string, string>> { new("symbol", symbol), new("limit", "1000") };
        if (fromId is { } id)
        {
            parameters.Add(new("fromId", id.ToString(CultureInfo.InvariantCulture)));
        }
        else
        {
            parameters.Add(new("startTime", start.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture)));
            parameters.Add(new("endTime", (end.ToUnixTimeMilliseconds() - 1).ToString(CultureInfo.InvariantCulture)));
        }

        parameters.Add(new("recvWindow", "10000"));
        parameters.Add(new("timestamp", _clock.GetUtcNow().ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture)));
        var query = Signing.Query(parameters);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/fapi/v1/userTrades?" + query + "&signature=" + Signing.Binance(credentials.ApiSecret, query));
        request.Headers.Add("X-MBX-APIKEY", credentials.ApiKey);
        using var response = await http.SendAsync(request, ct).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new ExchangeException(FormattableString.Invariant($"Binance answered HTTP {(int)response.StatusCode}."));
        }

        var rows = await response.Content.ReadFromJsonAsync<List<BinanceUserTrade>>(Json.Options, ct).ConfigureAwait(false) ?? [];
        return fromId is null ? rows : rows.Where(r => r.Time < end.ToUnixTimeMilliseconds()).ToList();
    }
}

internal sealed record BinanceUserTrade(
    long Id,
    string Symbol,
    bool Buyer,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] decimal Price,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] decimal Qty,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] decimal Commission,
    string CommissionAsset,
    long Time);
