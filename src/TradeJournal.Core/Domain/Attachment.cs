namespace TradeJournal.Core.Domain;

/// <summary>A screenshot (or any file) kept next to a trade. The file lives in the journal's attachment folder.</summary>
public sealed class Attachment
{
    public int Id { get; set; }
    public Guid TradeId { get; set; }
    public string OriginalName { get; set; } = string.Empty;

    /// <summary>File name inside the attachment folder: the SHA-256 of the content plus the extension.</summary>
    public string StoredName { get; set; } = string.Empty;

    public long SizeBytes { get; set; }
    public DateTimeOffset AddedAt { get; set; }
}
