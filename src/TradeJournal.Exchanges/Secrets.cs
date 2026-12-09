using System.Text.Json;

namespace TradeJournal.Exchanges;

/// <summary>An API key pair. Use a key created with read-only permission; the journal never needs more.</summary>
public sealed record ExchangeCredentials(string ApiKey, string ApiSecret)
{
    public override string ToString() => $"ExchangeCredentials {{ ApiKey = {Mask(ApiKey)}, ApiSecret = *** }}";

    public static string Mask(string key) => string.IsNullOrEmpty(key) || key.Length <= 6 ? "***" : key[..3] + "…" + key[^3..];
}

/// <summary>
/// Stores secrets outside the database. On Windows the app uses DPAPI (current user); tests use the in-memory store.
/// Implementations must never write the secret in plain text.
/// </summary>
public interface ISecretStore
{
    Task SaveAsync(string name, ReadOnlyMemory<byte> secret, CancellationToken ct = default);
    Task<byte[]?> LoadAsync(string name, CancellationToken ct = default);
    Task DeleteAsync(string name, CancellationToken ct = default);
}

public static class SecretStoreExtensions
{
    public static Task SaveCredentialsAsync(this ISecretStore store, string exchange, ExchangeCredentials credentials, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        return store.SaveAsync("exchange-" + exchange, JsonSerializer.SerializeToUtf8Bytes(credentials), ct);
    }

    public static async Task<ExchangeCredentials?> LoadCredentialsAsync(this ISecretStore store, string exchange, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var bytes = await store.LoadAsync("exchange-" + exchange, ct).ConfigureAwait(false);
        return bytes is null ? null : JsonSerializer.Deserialize<ExchangeCredentials>(bytes);
    }
}

/// <summary>Keeps secrets in process memory only. For tests and for "don't remember my key".</summary>
public sealed class InMemorySecretStore : ISecretStore
{
    private readonly Dictionary<string, byte[]> _items = new(StringComparer.Ordinal);

    public Task SaveAsync(string name, ReadOnlyMemory<byte> secret, CancellationToken ct = default)
    {
        lock (_items)
        {
            _items[name] = secret.ToArray();
        }

        return Task.CompletedTask;
    }

    public Task<byte[]?> LoadAsync(string name, CancellationToken ct = default)
    {
        lock (_items)
        {
            return Task.FromResult(_items.TryGetValue(name, out var v) ? (byte[]?)v.ToArray() : null);
        }
    }

    public Task DeleteAsync(string name, CancellationToken ct = default)
    {
        lock (_items)
        {
            _items.Remove(name);
        }

        return Task.CompletedTask;
    }
}
