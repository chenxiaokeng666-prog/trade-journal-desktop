<!-- trade-journal-desktop · README styled per stanisic-dev README-STYLE.md -->
<p align="center">
  <a href="https://github.com/stanisic-dev/trade-journal-desktop">
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="docs/media/banner-dark.png">
      <source media="(prefers-color-scheme: light)" srcset="docs/media/banner-light.png">
      <img alt="trade-journal-desktop — Windows trade journal for exchange history" src="docs/media/banner-dark.png" width="100%">
    </picture>
  </a>
</p>

<p align="center">
  <a href="https://github.com/stanisic-dev/trade-journal-desktop/actions/workflows/ci.yml"><img alt="CI" src="https://github.com/stanisic-dev/trade-journal-desktop/actions/workflows/ci.yml/badge.svg"></a>
  <a href="LICENSE"><img alt="License: MIT" src="https://img.shields.io/badge/license-MIT-2ea44f?style=flat-square"></a>
  <a href="https://github.com/stanisic-dev/trade-journal-desktop/releases"><img alt="Release" src="https://img.shields.io/github/v/release/stanisic-dev/trade-journal-desktop?style=flat-square&color=ff8a3d"></a>
  <a href="https://github.com/stanisic-dev/trade-journal-desktop"><img alt="C#" src="https://img.shields.io/badge/language-C%23-512bd4?style=flat-square&logo=dotnet&logoColor=white"></a>
  <a href="https://github.com/stanisic-dev/trade-journal-desktop"><img alt=".NET 9" src="https://img.shields.io/badge/.NET-9-512bd4?style=flat-square"></a>
  <a href="https://github.com/stanisic-dev/trade-journal-desktop"><img alt="WPF" src="https://img.shields.io/badge/WPF-Fluent-0078d4?style=flat-square"></a>
  <a href="https://github.com/stanisic-dev/trade-journal-desktop"><img alt="SQLite" src="https://img.shields.io/badge/SQLite-EF%20Core%209-003b57?style=flat-square"></a>
  <a href="https://github.com/stanisic-dev/trade-journal-desktop"><img alt="Coverage" src="https://img.shields.io/badge/coverage-97%25-2da44e?style=flat-square"></a>
</p>

# trade-journal-desktop

**Windows trade journal for exchange history**

A Windows trade journal that reads your exchange history and tells you where your results actually come from. Drop
in a Binance, Bybit or OKX export (or any broker's CSV), or download closed trades with a read-only API key, and get
win rate, profit factor, expectancy in money and in R, drawdown, and the same numbers split by symbol, weekday, hour,
tag and side. Each trade carries tags, notes, the risk you took, MFE/MAE and screenshots. Everything stays in one
SQLite file on your machine.

<p align="center">
  <a href="https://github.com/stanisic-dev/trade-journal-desktop/releases/latest"><img alt="Download the latest release" src="https://img.shields.io/badge/%E2%AC%87%20%20Download-latest%20release-ff5a1f?style=for-the-badge"></a>
</p>

![Trade Journal on Windows: dashboard, trades, import and settings in dark and light theme (screenshots of the real window, taken by CI)](docs/media/hero.gif)

<sub>Every frame is the real WPF window, rendered by the `--screenshot` mode of the released exe on `windows-latest`
with the bundled demo journal (invented trades). See [Screenshots](#screenshots).</sub>

## Background

I build [Formion](https://formion.ai), a trading terminal. Its Journal tab and trade audit started from one
observation: most traders can tell you their P&L, few can tell you *which* setups, hours or habits produce it. The
answer is in the history they already have, but every exchange exports it in a different shape, some as positions,
some as raw fills.

This app is the offline, open-source version of that idea for people who want their journal as a file on their own
disk. It reads the exports as they come, rebuilds round trips from fills where needed, and keeps the statistics honest:
exact decimals, R only where you recorded the risk, open positions reported instead of guessed. It contains no
Formion code, servers or data.

## What it does

| | |
| --- | --- |
| **CSV import** | Binance futures trade history, Bybit closed P&L, OKX position history and a generic format, detected from the header. A preview shows the format, the trades, skipped rows with the reason and positions still open. Importing the same file twice adds nothing. |
| **Exchange download** | Bybit v5 closed P&L and Binance USD-M fills over read-only keys, in 7-day windows with progress and cancel. Keys are sealed with Windows DPAPI, never stored in the journal. |
| **Fills → trades** | Fill-level history is rebuilt into round trips with average cost: scale-ins, partial exits and flips through zero each land in the right trade with their fees. |
| **Dashboard** | KPI tiles, equity curve with drawdown, breakdown by symbol / weekday / hour / tag / side, R histogram; period, symbol and tag filters. |
| **Trade detail** | Tags, notes, initial risk (enables R), MFE and MAE (enables capture), screenshot attachments stored by content hash. |
| **Look** | .NET 9 Fluent theme, dark and light, SVG icons, keyboard shortcuts (Ctrl+1…4 pages, Ctrl+T theme), in-app dialogs instead of message boxes. |

## Quick start

Download `TradeJournal-<version>-win-x64.exe` (or the installer) from
[Releases](https://github.com/stanisic-dev/trade-journal-desktop/releases) and run it. To try it with sample data:

```powershell
.\TradeJournal-1.0.0-win-x64.exe --demo
```

From source on Windows (with the .NET 9 SDK):

```bash
git clone https://github.com/stanisic-dev/trade-journal-desktop && cd trade-journal-desktop
dotnet run --project src/TradeJournal.App -- --demo
```

### "Windows protected your PC"

The exe is not code-signed yet, so SmartScreen shows **unknown publisher** the first time. Click **More info → Run
anyway**. Before that, check that the file is the one CI built — every release lists the hashes in its notes and in
`SHA256SUMS.txt`:

```powershell
Get-FileHash .\TradeJournal-1.0.0-win-x64.exe -Algorithm SHA256
```

The value must match the line for that file. The installer installs per user and needs no admin rights.

## Screenshots

The `windows-app` CI job builds the exe and starts it with `--screenshot shots`: it opens a temporary journal with the
demo data, renders Dashboard, Trades, Import and Settings in dark and light theme at 1440 × 900 and exits. The eight
PNGs are the `app-screenshots` artifact of each run (and of each release). `tools/make-hero.sh <folder>` copies them to
`docs/media/app-*.png` and builds `hero.gif` / `hero.mp4` for this page.

| dark | light |
| --- | --- |
| ![Dashboard, dark](docs/media/app-dashboard-dark.png) | ![Dashboard, light](docs/media/app-dashboard-light.png) |
| ![Trades, dark](docs/media/app-trades-dark.png) | ![Trades, light](docs/media/app-trades-light.png) |
| ![Import, dark](docs/media/app-import-dark.png) | ![Import, light](docs/media/app-import-light.png) |
| ![Settings, dark](docs/media/app-settings-dark.png) | ![Settings, light](docs/media/app-settings-light.png) |

The same statistics, computed by `TradeJournal.Core` and drawn to SVG by `tools/TradeJournal.Preview` (runs on any
OS, used by the Linux CI job):

| core report, dark | core report, light |
| --- | --- |
| ![Core report, dark](docs/media/core-report-dark.png) | ![Core report, light](docs/media/core-report-light.png) |

## Building the Windows exe

The release is built by GitHub Actions, not on a developer machine.

- **Tag:** `git tag v1.0.0 && git push origin v1.0.0` runs `release.yml`, attaches the exe, zip, installer and
  `SHA256SUMS.txt` to a GitHub Release with notes from this repo's CHANGELOG.
- **Manual:** Actions → **Release** → **Run workflow**, choose the branch and a version, or
  `gh workflow run release.yml -f version=1.0.0`. This builds the same files and uploads them as the workflow artifact
  `trade-journal-<version>` without creating a release (`gh run download` fetches them).

## Architecture

```mermaid
flowchart LR
  CSV[CSV exports] --> Core
  API[Read-only APIs] --> Ex[Exchanges] --> Core
  Core["Core: importers · position builder · stats · chart math"] --> Data["Data: EF Core + SQLite"]
  Data --> App["App: WPF + MVVM"]
  Core --> App
```

Everything that produces a number is in `TradeJournal.Core`, a plain `net9.0` library with no I/O, tested on Linux,
macOS and Windows. The WPF project arranges and draws; its charts take their scales and ticks from the core. Details in
[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) and the decision records in [docs/adr](docs/adr).

| project | what |
| --- | --- |
| `src/TradeJournal.Core` | model, CSV reader, importers, position builder, statistics, chart math, demo data |
| `src/TradeJournal.Data` | EF Core context and migrations, repository, attachment store |
| `src/TradeJournal.Exchanges` | signed read-only history requests, secret store contract |
| `src/TradeJournal.App` | WPF views, view models, DPAPI, themes, screenshot mode |
| `tools/TradeJournal.Preview` | renders the demo journal's report to SVG |

## Development

```bash
dotnet tool restore
make verify        # format check, warnings-as-errors build, 98 tests with coverage, preview render
```

`make` builds `TradeJournal.Linux.slnf`, which leaves out the Windows projects, so it works on Linux and macOS too.
CI additionally builds the full solution, runs the Windows-only tests and the screenshot pass on `windows-latest`.
Supported CSV columns are listed in [docs/import-formats.md](docs/import-formats.md); planned work in
[ROADMAP.md](ROADMAP.md).

## Project structure

```text
Directory.Build.props
Directory.Packages.props
TradeJournal.Linux.slnf
TradeJournal.sln
global.json
installer/TradeJournal.iss
src/TradeJournal.App/
src/TradeJournal.Core/
src/TradeJournal.Data/
src/TradeJournal.Exchanges/
tests/Directory.Build.props
tests/TradeJournal.App.Tests/
tests/TradeJournal.Core.Tests/
tests/TradeJournal.Data.Tests/
tests/TradeJournal.Exchanges.Tests/
tools/TradeJournal.Preview/
tools/make-hero.sh
```

## Limits

- Windows 10/11 only for the app. The core and data layers are cross-platform; a second shell is on the roadmap.
- Exchange CSV layouts change. The importers follow the documented column names with aliases; the fixtures are
  hand-made in those layouts, not real exports. Unknown layouts can be converted to the generic format.
- Binance fees paid in BNB cannot be valued from the file and are counted as zero, with a warning.
- MFE/MAE are entered or imported, not computed from price history.
- The exe is unsigned (see above). There is no auto-update.

## Roadmap

What is planned next is in [ROADMAP.md](ROADMAP.md).

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Issues and pull requests are welcome. Please keep changes small and run the tests before opening a PR; a bug report with a failing input is the most useful thing you can send me.

## License

[MIT](LICENSE) © Stanišić (stanisic-dev)

---

<p align="center">
  <a href="https://github.com/stanisic-dev"><img alt="stanisic-dev" src="docs/media/banner-mark.svg" width="28" height="28"></a><br>
  <sub>Part of the <a href="https://github.com/stanisic-dev"><b>stanisic-dev</b></a> portfolio · built by Stanišić in Belgrade · <a href="mailto:stanisic.dev@gmail.com">stanisic.dev@gmail.com</a></sub>
</p>
