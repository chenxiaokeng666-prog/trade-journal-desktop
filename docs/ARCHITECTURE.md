# Architecture

Trade Journal is a Windows desktop app with a platform-free core. Everything that decides a number lives in
`TradeJournal.Core`, which has no UI, no database and no network code and is tested on Linux, macOS and Windows.
The WPF project only arranges, edits and draws what the core and the data layer give it.

```mermaid
flowchart LR
  subgraph Sources
    CSV[CSV exports<br/>Binance · Bybit · OKX · generic]
    API[Read-only APIs<br/>Bybit v5 · Binance USD-M]
  end

  subgraph Core["TradeJournal.Core (net9.0, pure)"]
    CsvTable[CsvTable<br/>RFC 4180 reader]
    Importers[ImporterRegistry<br/>format detection]
    PB[PositionBuilder<br/>fills → round trips]
    Stats[JournalStats<br/>summary · equity · breakdowns · R]
    Charts[ChartMath<br/>ticks · scales · polylines]
  end

  subgraph Exchanges["TradeJournal.Exchanges"]
    Sign[Signing<br/>HMAC-SHA256]
    Hist[BybitHistory · BinanceHistory]
    Secrets[ISecretStore]
  end

  subgraph Data["TradeJournal.Data (EF Core)"]
    Repo[TradeRepository<br/>idempotent add · filters]
    Att[AttachmentStore<br/>SHA-256 named files]
    DB[(SQLite journal.db<br/>WAL)]
  end

  subgraph App["TradeJournal.App (WPF, net9.0-windows)"]
    VM[ViewModels<br/>CommunityToolkit.Mvvm]
    Views[Views + Fluent theme<br/>dark · light]
    Draw[EquityChart · BarList · RHistogram]
    DPAPI[DpapiSecretStore]
  end

  CSV --> CsvTable --> Importers --> PB
  API --> Hist --> PB
  Sign --> Hist
  Importers --> Repo
  Hist --> Repo
  Repo --> DB
  Att --> DB
  Repo --> VM --> Stats
  VM --> Views
  Views --> Draw --> Charts
  DPAPI -. implements .-> Secrets
  Secrets --> Hist
```

## Layers

| project | target | depends on | job |
| --- | --- | --- | --- |
| `TradeJournal.Core` | net9.0 | — | Model, CSV reading, importers, the position builder, statistics, chart geometry, demo data. |
| `TradeJournal.Data` | net9.0 | Core | EF Core context, migrations, the repository, the attachment store. |
| `TradeJournal.Exchanges` | net9.0 | Core | Signed read-only history requests, secret store contract. |
| `TradeJournal.App` | net9.0-windows | all | WPF views and view models, DPAPI, theme switching, screenshot mode. |
| `tools/TradeJournal.Preview` | net9.0 | Core | Renders the demo journal's report to SVG for the README. |

The dependency direction never points back: the core does not know a database exists, the data layer does not know
about WPF. That is what lets 98 of the tests run on any OS in CI, and what keeps the Windows-only part thin.

## Data flow of an import

1. **Read.** `CsvTable` parses the file (quoted fields, BOM, `,` `;` or tab). Header lookups ignore case, spaces and
   punctuation, so `Realized Profit` and `realized_profit` are the same column.
2. **Detect.** `ImporterRegistry` asks each importer whether all of its required columns exist; exchange formats are
   tried before the generic one.
3. **Build trades.** Position-level exports (Bybit, OKX, generic) map one row to one trade. Fill-level sources
   (Binance CSV and API) go through `PositionBuilder`, which tracks each symbol from flat to flat with average cost.
4. **Preview.** The app shows the format, the trade count, skipped rows with reasons and positions still open at the
   end of the file. Nothing is written yet.
5. **Commit.** `TradeRepository.AddAsync` skips any trade whose `(Source, ExternalId)` is already stored. External ids are
   exchange ids where they exist, otherwise a hash of the row or of the fills, so the same file imports once.

## Storage

- One SQLite file per journal in `%LOCALAPPDATA%\TradeJournal`, opened in WAL mode.
- Money is `decimal`, stored as text, so 0.1 + 0.2 stays 0.3. Times are `DateTimeOffset` stored as 64-bit integers so
  SQLite can sort and range-filter them (ADR 3).
- Tags are a many-to-many table; unused tags are removed when the last trade drops them.
- Screenshots are copied into `attachments\` under the SHA-256 of their content. The same image attached to two trades
  is stored once and deleted with its last reference.
- API keys never touch the database: `DpapiSecretStore` writes them to `secrets\*.bin`, encrypted for the current
  Windows user (ADR 6).

## UI

MVVM with CommunityToolkit.Mvvm source generators. The shell holds four pages (Dashboard, Trades, Import, Settings), a
toast stack and an in-app confirmation dialog; the app never calls `MessageBox`. WPF's .NET 9 Fluent theme provides the
controls; `ThemeService` swaps it together with the app's own colour dictionary, and every chart brush is a
`DynamicResource`, so a theme switch repaints without reloading data.

The charts are small `FrameworkElement`s that draw in `OnRender`. Their scales and tick choice come from
`ChartMath` in the core, which the preview tool uses too, so the README preview and the app agree on every tick.

## Testing

| suite | runs on | what it covers |
| --- | --- | --- |
| `Core.Tests` (71) | Linux, macOS, Windows | CSV parsing, number/date shapes, position builder incl. a 200-case property test, all importers on fixtures, statistics, chart math, demo data |
| `Data.Tests` (17) | Linux, macOS, Windows | Migrations, exact decimal round trip, idempotent import, filters, tag clean-up, attachments and cascade delete |
| `Exchanges.Tests` (10) | Linux, macOS, Windows | HMAC known vector, Bybit and Binance signatures, cursor paging, 7-day windows, error mapping, key masking |
| `App.Tests` (6) | Windows | DPAPI round trip and tamper handling, command line, display formats |
| screenshot run | Windows | Starts the real exe with `--screenshot`, renders all four pages in both themes, fails without 8 PNGs |

CI fails below 80 % line coverage on the cross-platform suites (currently about 97 %).
