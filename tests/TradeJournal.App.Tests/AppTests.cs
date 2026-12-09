using System.IO;
using System.Text;
using TradeJournal.App.Services;
using TradeJournal.App.ViewModels;
using TradeJournal.Exchanges;

namespace TradeJournal.App.Tests;

public class AppTests
{
    [Fact]
    public async Task Dpapi_store_round_trips_and_never_writes_plain_text()
    {
        var folder = Path.Combine(Path.GetTempPath(), "tj-dpapi-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new DpapiSecretStore(folder);
            await store.SaveCredentialsAsync("bybit", new ExchangeCredentials("visible-key-abc", "very-secret-value"));
            var raw = Encoding.UTF8.GetString(await File.ReadAllBytesAsync(Path.Combine(folder, "exchange-bybit.bin")));
            Assert.DoesNotContain("very-secret-value", raw, StringComparison.Ordinal);
            Assert.DoesNotContain("visible-key-abc", raw, StringComparison.Ordinal);
            Assert.Equal("very-secret-value", (await store.LoadCredentialsAsync("bybit"))!.ApiSecret);
            await store.DeleteAsync("exchange-bybit");
            Assert.Null(await store.LoadCredentialsAsync("bybit"));
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }
    }

    [Fact]
    public async Task Tampered_dpapi_file_reads_as_missing()
    {
        var folder = Path.Combine(Path.GetTempPath(), "tj-dpapi-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        await File.WriteAllBytesAsync(Path.Combine(folder, "exchange-binance.bin"), [1, 2, 3, 4]);
        Assert.Null(await new DpapiSecretStore(folder).LoadCredentialsAsync("binance"));
        Directory.Delete(folder, true);
    }

    [Fact]
    public void Command_line_parses_flags()
    {
        var a = CommandLine.Parse(["--demo", "--data", @"C:\j", "--screenshot", "shots"]);
        Assert.True(a.Demo);
        Assert.Equal(@"C:\j", a.DataFolder);
        Assert.Equal("shots", a.Screenshot);
        Assert.Equal(new CommandLine(null, false, null), CommandLine.Parse(["--data"]));
    }

    [Theory]
    [InlineData(1234.5, "1,234.50 USDT")]
    [InlineData(-12, "−12.00 USDT")]
    public void Money_format(double v, string expected) => Assert.Equal(expected, Fmt.Money((decimal)v, "USDT"));

    [Fact]
    public void R_and_percent_formats()
    {
        Assert.Equal("+1.50 R", Fmt.R(1.5m));
        Assert.Equal("−0.25 R", Fmt.R(-0.25m));
        Assert.Equal("—", Fmt.R(null));
        Assert.Equal("47.5 %", Fmt.Percent(0.475m));
    }
}
