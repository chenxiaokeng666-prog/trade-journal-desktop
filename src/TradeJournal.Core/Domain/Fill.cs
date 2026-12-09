namespace TradeJournal.Core.Domain;

public enum FillSide
{
    Buy,
    Sell,
}

/// <summary>One execution as an exchange reports it. Several fills make one round-trip <see cref="Trade"/>.</summary>
/// <param name="Time">Execution time.</param>
/// <param name="Symbol">Instrument, e.g. BTCUSDT.</param>
/// <param name="Side">Buy or sell.</param>
/// <param name="Quantity">Positive size in base units or contracts.</param>
/// <param name="Price">Execution price.</param>
/// <param name="Fee">Fee as a positive number (a rebate is negative).</param>
/// <param name="Id">Exchange trade id when known.</param>
public sealed record Fill(DateTimeOffset Time, string Symbol, FillSide Side, decimal Quantity, decimal Price, decimal Fee, string? Id = null);
