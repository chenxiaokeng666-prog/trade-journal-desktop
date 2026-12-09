using System.Security.Cryptography;
using System.Text;
using TradeJournal.Exchanges;

namespace TradeJournal.App.Services;

/// <summary>
/// Windows DPAPI, current-user scope: the file can only be decrypted by the same Windows account on the same machine.
/// An app-specific entropy value keeps other DPAPI users from opening it by accident. Nothing is written in plain text.
/// </summary>
public sealed class DpapiSecretStore(string folder) : ISecretStore
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("stanisic-dev/trade-journal-desktop/v1");

    public async Task SaveAsync(string name, ReadOnlyMemory<byte> secret, CancellationToken ct = default)
    {
        Directory.CreateDirectory(folder);
        var sealedBytes = ProtectedData.Protect(secret.ToArray(), Entropy, DataProtectionScope.CurrentUser);
        var path = PathOf(name);
        var tmp = path + ".tmp";
        await File.WriteAllBytesAsync(tmp, sealedBytes, ct);
        File.Move(tmp, path, overwrite: true);
    }

    public async Task<byte[]?> LoadAsync(string name, CancellationToken ct = default)
    {
        var path = PathOf(name);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return ProtectedData.Unprotect(await File.ReadAllBytesAsync(path, ct), Entropy, DataProtectionScope.CurrentUser);
        }
        catch (CryptographicException)
        {
            // Sealed by another Windows account or machine: treat as missing.
            return null;
        }
    }

    public Task DeleteAsync(string name, CancellationToken ct = default)
    {
        File.Delete(PathOf(name));
        return Task.CompletedTask;
    }

    private string PathOf(string name)
    {
        var safe = string.Concat(name.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_'));
        return Path.Combine(folder, safe + ".bin");
    }
}
