using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TradeJournal.Core.Domain;

namespace TradeJournal.Exchanges;

/// <summary>
/// Bybit v5 <c>GET /v5/position/closed-pnl</c> (category linear). Each row is one closed position, so no fill rebuilding is
/// needed. The endpoint is read-only; the key only needs "Contract — Orders/Positions: read".
/// </summary>
public sealed class BybitHistory(HttpClient http, ExchangeCredentials credentials, TimeProvider? clock = null) : IExchangeHistory
{
    public const string DefaultBaseUrl = "https://api.bybit.com";
    private const int RecvWindow = 10_000;
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    public string Exchange => "bybit";

    public async Task<IReadOnlyList<Trade>> ClosedTradesAsync(DateTimeOffset since, DateTimeOffset until, IReadOnlyList<string> symbols, IProgress<ImportProgress>? progress = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(symbols);
        var trades = new List<Trade>();
        foreach (var (start, end) in TimeWindows.Split(since, until, TimeSpan.FromDays(7)))
        {
            progress?.Report(new ImportProgress(start, end, trades.Count));
            string? cursor = null;
            do
            {
                var parameters = new List<KeyValuePair<string, string>>
                {
                    new("category", "linear"),
                    new("startTime", start.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture)),
                    new("endTime", end.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture)),
                    new("limit", "100"),
                };
                if (cursor is not null)
                {
                    parameters.Add(new("cursor", cursor));
                }

                var page = await GetAsync(parameters, ct).ConfigureAwait(false);
                foreach (var row in page.List)
                {
                    if (symbols.Count == 0 || symbols.Contains(row.Symbol, StringComparer.OrdinalIgnoreCase))
                    {
                        trades.Add(ToTrade(row));
                    }
                }

                cursor = string.IsNullOrEmpty(page.NextPageCursor) || page.List.Count == 0 ? null : page.NextPageCursor;
            }
            while (cursor is not null);
        }

        return trades;
    }

    internal static Trade ToTrade(BybitClosedPnl row)
    {
        var fees = Math.Abs(row.OpenFee) + Math.Abs(row.CloseFee);
        return new Trade
        {
            Source = "bybit-api",
            ExternalId = row.OrderId,
            Symbol = row.Symbol.ToUpperInvariant(),

            // The row's side is the closing order: Sell closes a long.
            Side = row.Side.Equals("Sell", StringComparison.OrdinalIgnoreCase) ? TradeSide.Long : TradeSide.Short,
            OpenedAt = DateTimeOffset.FromUnixTimeMilliseconds(row.CreatedTime),
            ClosedAt = DateTimeOffset.FromUnixTimeMilliseconds(row.UpdatedTime),
            Quantity = row.Qty,
            EntryPrice = row.AvgEntryPrice,
            ExitPrice = row.AvgExitPrice,
            GrossPnl = row.ClosedPnl + fees,
            Fees = fees,
        };
    }

    private async Task<BybitPage> GetAsync(List<KeyValuePair<string, string>> parameters, CancellationToken ct)
    {
        var query = Signing.Query(parameters);
        var ts = _clock.GetUtcNow().ToUnixTimeMilliseconds();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/v5/position/closed-pnl?" + query);
        request.Headers.Add("X-BAPI-API-KEY", credentials.ApiKey);
        request.Headers.Add("X-BAPI-TIMESTAMP", ts.ToString(CultureInfo.InvariantCulture));
        request.Headers.Add("X-BAPI-RECV-WINDOW", RecvWindow.ToString(CultureInfo.InvariantCulture));
        request.Headers.Add("X-BAPI-SIGN", Signing.Bybit(credentials.ApiSecret, ts, credentials.ApiKey, RecvWindow, query));
        using var response = await http.SendAsync(request, ct).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new ExchangeException(FormattableString.Invariant($"Bybit answered HTTP {(int)response.StatusCode}."));
        }

        var body = await response.Content.ReadFromJsonAsync<BybitEnvelope>(Json.Options, ct).ConfigureAwait(false)
            ?? throw new ExchangeException("Bybit sent an empty answer.");
        if (body.RetCode != 0)
        {
            throw new ExchangeException(FormattableString.Invariant($"Bybit refused the request ({body.RetCode}: {body.RetMsg})."));
        }

        return body.Result ?? new BybitPage();
    }
}

internal sealed record BybitEnvelope(int RetCode, string RetMsg, BybitPage? Result);

internal sealed record BybitPage
{
    public List<BybitClosedPnl> List { get; init; } = [];
    public string? NextPageCursor { get; init; }
}

internal sealed record BybitClosedPnl(
    string Symbol,
    string OrderId,
    string Side,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] decimal Qty,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] decimal AvgEntryPrice,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] decimal AvgExitPrice,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] decimal ClosedPnl,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] decimal OpenFee,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] decimal CloseFee,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] long CreatedTime,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] long UpdatedTime);

internal static class Json
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };
}
