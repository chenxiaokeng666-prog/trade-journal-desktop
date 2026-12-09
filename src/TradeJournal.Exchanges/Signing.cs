using System.Security.Cryptography;
using System.Text;

namespace TradeJournal.Exchanges;

/// <summary>HMAC-SHA256 request signatures as Bybit v5 and Binance USDⓈ-M define them.</summary>
public static class Signing
{
    public static string HmacHex(string secret, string payload)
    {
        ArgumentNullException.ThrowIfNull(secret);
        ArgumentNullException.ThrowIfNull(payload);
        return Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(payload)));
    }

    /// <summary>Bybit v5 GET: HMAC(secret, timestamp + apiKey + recvWindow + queryString).</summary>
    public static string Bybit(string secret, long timestamp, string apiKey, int recvWindow, string query) =>
        HmacHex(secret, FormattableString.Invariant($"{timestamp}{apiKey}{recvWindow}{query}"));

    /// <summary>Binance: HMAC(secret, the full query string including timestamp).</summary>
    public static string Binance(string secret, string query) => HmacHex(secret, query);

    public static string Query(IEnumerable<KeyValuePair<string, string>> parameters) =>
        string.Join('&', parameters.Select(p => Uri.EscapeDataString(p.Key) + "=" + Uri.EscapeDataString(p.Value)));
}
