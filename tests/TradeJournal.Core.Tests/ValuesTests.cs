using TradeJournal.Core.Import;

namespace TradeJournal.Core.Tests;

public class ValuesTests
{
    [Theory]
    [InlineData("1,234.50", 1234.50)]
    [InlineData("12.5 USDT", 12.5)]
    [InlineData("-0.0042", -0.0042)]
    [InlineData("(3.10)", -3.10)]
    [InlineData("0,25", 0.25)]
    [InlineData("1e-3", 0.001)]
    [InlineData("45%", 45)]
    public void Parses_number_shapes(string raw, double expected) =>
        Assert.Equal((decimal)expected, Values.Decimal(raw));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Blank_is_null(string? raw) => Assert.Null(Values.Decimal(raw));

    [Fact]
    public void Garbage_number_throws_format_exception() => Assert.Throws<FormatException>(() => Values.Decimal("abc"));

    [Theory]
    [InlineData("2026-07-01 09:00:00")]
    [InlineData("2026-07-01T09:00:00Z")]
    [InlineData("2026-07-01T09:00:00.000Z")]
    [InlineData("1782896400000")]
    [InlineData("1782896400")]
    [InlineData("2026-07-01T11:00:00+02:00")]
    public void Parses_dates_as_utc(string raw) =>
        Assert.Equal(new DateTimeOffset(2026, 7, 1, 9, 0, 0, TimeSpan.Zero), Values.Date(raw, "t"));

    [Fact]
    public void Bad_date_names_the_column()
    {
        var ex = Assert.Throws<FormatException>(() => Values.Date("yesterday", "Open time"));
        Assert.Contains("Open time", ex.Message, StringComparison.Ordinal);
    }
}
