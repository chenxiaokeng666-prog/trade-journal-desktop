using System.Text;

namespace TradeJournal.Core.Import;

/// <summary>
/// A parsed CSV file: RFC 4180 quoting (quoted fields, doubled quotes, line breaks inside quotes), comma, semicolon
/// or tab delimiter detected from the header line, UTF-8 BOM ignored, blank lines skipped.
/// </summary>
public sealed class CsvTable
{
    private readonly Dictionary<string, int> _index;

    private CsvTable(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        Headers = headers;
        Rows = rows;
        _index = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < headers.Count; i++)
        {
            _index.TryAdd(NormalizeHeader(headers[i]), i);
        }
    }

    public IReadOnlyList<string> Headers { get; }
    public IReadOnlyList<IReadOnlyList<string>> Rows { get; }

    public static CsvTable Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length > 0 && text[0] == '﻿')
        {
            text = text[1..];
        }

        var delimiter = DetectDelimiter(text);
        var records = ReadRecords(text, delimiter).Where(r => r.Count > 1 || (r.Count == 1 && r[0].Length > 0)).ToList();
        if (records.Count == 0)
        {
            return new CsvTable([], []);
        }

        var headers = records[0].Select(h => h.Trim()).ToList();
        return new CsvTable(headers, records.Skip(1).ToList());
    }

    public static async Task<CsvTable> LoadAsync(Stream stream, CancellationToken ct = default)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return Parse(await reader.ReadToEndAsync(ct).ConfigureAwait(false));
    }

    /// <summary>Lower case, letters and digits only: "Realized Profit" and "realized_profit" are the same column.</summary>
    public static string NormalizeHeader(string header)
    {
        ArgumentNullException.ThrowIfNull(header);
        var sb = new StringBuilder(header.Length);
        foreach (var c in header)
        {
            if (char.IsLetterOrDigit(c))
            {
                sb.Append(char.ToLowerInvariant(c));
            }
        }

        return sb.ToString();
    }

    /// <summary>Column index of the first alias that exists, or -1.</summary>
    public int Find(params string[] aliases)
    {
        foreach (var alias in aliases)
        {
            if (_index.TryGetValue(NormalizeHeader(alias), out var i))
            {
                return i;
            }
        }

        return -1;
    }

    public bool Has(params string[] aliases) => Find(aliases) >= 0;

    private static char DetectDelimiter(string text)
    {
        var end = text.IndexOf('\n', StringComparison.Ordinal);
        var first = end < 0 ? text : text[..end];
        var candidates = new[] { ',', ';', '\t' };
        return candidates.OrderByDescending(c => first.Count(x => x == c)).First();
    }

    private static List<List<string>> ReadRecords(string text, char delimiter)
    {
        var records = new List<List<string>>();
        var record = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        quoted = false;
                    }
                }
                else
                {
                    field.Append(c);
                }

                continue;
            }

            if (c == '"' && field.Length == 0)
            {
                quoted = true;
            }
            else if (c == delimiter)
            {
                record.Add(field.ToString());
                field.Clear();
            }
            else if (c is '\n' or '\r')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                }

                record.Add(field.ToString());
                field.Clear();
                records.Add(record);
                record = [];
            }
            else
            {
                field.Append(c);
            }
        }

        if (field.Length > 0 || record.Count > 0)
        {
            record.Add(field.ToString());
            records.Add(record);
        }

        return records;
    }
}
