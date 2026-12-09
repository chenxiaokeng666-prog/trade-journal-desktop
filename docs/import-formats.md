# Import formats

The format is detected from the header line. Column names are matched without case, spaces or punctuation, and each
column accepts the aliases listed. Numbers may use `1,234.50`, `12.5 USDT`, `(3.10)` for negatives, or a decimal
comma; dates may be `yyyy-MM-dd HH:mm:ss`, ISO 8601 or unix seconds / milliseconds. Times without an offset are UTC.

The sample files under `tests/TradeJournal.Core.Tests/Fixtures` are hand-made in each exchange's column layout; the
values are invented.

## Binance Futures — Trade History (fills)

| needed | aliases |
| --- | --- |
| time | `Date(UTC)`, `Time`, `Date`, `Time(UTC)` |
| symbol | `Symbol`, `Pair` |
| side | `Side` (BUY / SELL) |
| price | `Price` |
| quantity | `Quantity`, `Qty`, `Executed` |
| realised profit | `Realized Profit`, `Realized PnL` (used for detection) |
| optional | `Fee`, `Fee Asset`, `Trade ID` |

Fills are rebuilt into round trips (ADR 4). Fees paid in BNB are counted as zero and reported.

## Bybit — Closed P&L (positions)

| needed | aliases |
| --- | --- |
| symbol | `Contracts`, `Symbol`, `Market` |
| direction | `Closing Direction` (Close Long / Close Short / Sell / Buy) |
| quantity | `Qty`, `Quantity`, `Closed Qty` |
| prices | `Entry Price`, `Exit Price` |
| result | `Closed P&L` (already net of fees) |
| close time | `Trade Time(UTC+0)`, `Trade Time`, `Close Time` |
| optional | `Open Time`, `Opening Fee`, `Closing Fee`, `Order ID` |

## OKX — Position history

| needed | aliases |
| --- | --- |
| instrument | `Instrument` (`BTC-USDT-SWAP` becomes `BTCUSDT`) |
| direction | `Direction` (long / short) |
| times | `Open time`, `Close time` |
| prices | `Avg open price`, `Avg close price` |
| quantity | `Closed amount`, `Size` |
| result | `PnL` (gross) or `Realized PnL` (net) with `Fee` |

## Generic CSV (any broker)

```csv
id,symbol,side,opened_at,closed_at,qty,entry,exit,fees,risk,mfe,mae,tags,notes
t1,AAPL,long,2026-07-08T13:30:00Z,2026-07-08T15:00:00Z,50,210.00,214.00,2,100,260,40,breakout; a+ setup,Clean break
```

`pnl` is optional (computed from prices when missing). `risk` is the money at risk at entry and enables R multiples.
`mfe` / `mae` are the best open profit and worst open loss in money. Tags are separated by `;` or `|`.
