using TradeJournal.Core.Import;

namespace TradeJournal.Core.Tests;

public class CsvTableTests
{
    [Fact]
    public void Parses_quotes_doubled_quotes_and_newlines_inside_fields()
    {
        var t = CsvTable.Parse("a,b\n\"x, y\",\"he said \"\"hi\"\"\nnext line\"\n");
        Assert.Equal(["a", "b"], t.Headers);
        Assert.Single(t.Rows);
        Assert.Equal("x, y", t.Rows[0][0]);
        Assert.Equal("he said \"hi\"\nnext line", t.Rows[0][1]);
    }

    [Theory]
    [InlineData("a;b\n1;2", ';')]
    [InlineData("a\tb\n1\t2", '\t')]
    [InlineData("a,b\r\n1,2\r\n", ',')]
    public void Detects_delimiter(string text, char _)
    {
        var t = CsvTable.Parse(text);
        Assert.Equal(2, t.Headers.Count);
        Assert.Equal("2", t.Rows[0][1]);
    }

    [Fact]
    public void Ignores_bom_and_blank_lines()
    {
        var t = CsvTable.Parse("﻿Symbol,Side\n\nBTC,BUY\n\n");
        Assert.Equal("Symbol", t.Headers[0]);
        Assert.Single(t.Rows);
    }

    [Fact]
    public void Header_lookup_ignores_case_spaces_and_punctuation()
    {
        var t = CsvTable.Parse("Realized Profit,Date(UTC)\n1,2");
        Assert.Equal(0, t.Find("realized_profit"));
        Assert.Equal(1, t.Find("x", "date utc"));
        Assert.Equal(-1, t.Find("nope"));
    }

    [Fact]
    public void Empty_text_gives_empty_table()
    {
        var t = CsvTable.Parse(string.Empty);
        Assert.Empty(t.Headers);
        Assert.Empty(t.Rows);
    }
}
