using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using TradeJournal.Core.Domain;

namespace TradeJournal.Data;

/// <summary>
/// Copies screenshots into the journal's attachment folder under their SHA-256 name (so the same image attached
/// twice is stored once) and records them in the database. Only image types are accepted.
/// </summary>
public sealed class AttachmentStore(JournalDatabase database, string folder)
{
    public static IReadOnlySet<string> AllowedExtensions { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp" };

    /// <summary>Largest accepted file: 25 MB.</summary>
    public const long MaxBytes = 25L * 1024 * 1024;

    public string Folder { get; } = folder;

    public string PathOf(Attachment attachment)
    {
        ArgumentNullException.ThrowIfNull(attachment);
        return Path.Combine(Folder, attachment.StoredName);
    }

    public async Task<Attachment> AddAsync(Guid tradeId, string sourcePath, TimeProvider? clock = null, CancellationToken ct = default)
    {
        var info = new FileInfo(sourcePath);
        if (!info.Exists)
        {
            throw new FileNotFoundException("Screenshot not found.", sourcePath);
        }

        if (!AllowedExtensions.Contains(info.Extension))
        {
            throw new InvalidOperationException("Only image files can be attached (png, jpg, webp, gif, bmp).");
        }

        if (info.Length > MaxBytes)
        {
            throw new InvalidOperationException("The image is larger than 25 MB.");
        }

        Directory.CreateDirectory(Folder);
        string hash;
        await using (var input = info.OpenRead())
        {
            hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(input, ct).ConfigureAwait(false));
        }

        var stored = hash + info.Extension.ToLowerInvariant();
        var target = Path.Combine(Folder, stored);
        if (!File.Exists(target))
        {
            File.Copy(info.FullName, target);
        }

        await using var ctx = database.CreateContext();
        if (!await ctx.Trades.AnyAsync(t => t.Id == tradeId, ct).ConfigureAwait(false))
        {
            throw new KeyNotFoundException(FormattableString.Invariant($"Trade {tradeId} not found."));
        }

        var attachment = new Attachment
        {
            TradeId = tradeId,
            OriginalName = info.Name,
            StoredName = stored,
            SizeBytes = info.Length,
            AddedAt = (clock ?? TimeProvider.System).GetUtcNow(),
        };
        ctx.Attachments.Add(attachment);
        await ctx.SaveChangesAsync(ct).ConfigureAwait(false);
        return attachment;
    }

    /// <summary>Removes the record, and the file when no other attachment points at it.</summary>
    public async Task RemoveAsync(int attachmentId, CancellationToken ct = default)
    {
        await using var ctx = database.CreateContext();
        var attachment = await ctx.Attachments.FirstOrDefaultAsync(a => a.Id == attachmentId, ct).ConfigureAwait(false);
        if (attachment is null)
        {
            return;
        }

        ctx.Attachments.Remove(attachment);
        await ctx.SaveChangesAsync(ct).ConfigureAwait(false);
        if (!await ctx.Attachments.AnyAsync(a => a.StoredName == attachment.StoredName, ct).ConfigureAwait(false))
        {
            File.Delete(PathOf(attachment));
        }
    }
}
