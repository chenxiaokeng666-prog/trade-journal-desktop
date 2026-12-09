# Changelog

All notable changes to this project are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org/).

## [1.0.0] — 2026-12-09

### Added
- Architecture document with a data-flow diagram, eight ADRs, the import format reference, milestones and a
  GitHub bootstrap file for labels, milestones and issues.
- Per-user Inno Setup installer next to the single-file exe and the zip.
- `tools/make-hero.sh` builds the README clip from the screenshots of a CI run.
- Issue and pull request templates, CODEOWNERS, security policy.

## [0.5.0] — 2026-12-09

### Added
- CI: cross-platform suites on Linux, macOS and Windows with an 80 % line-coverage gate; WPF build, Windows-only tests
  and eight real screenshots from the built exe on `windows-latest`.
- Release workflow on tags or manual dispatch: self-contained single-file `win-x64` exe, zip, `SHA256SUMS.txt`,
  release notes taken from this file.
- `make verify` and a core report renderer that draws the demo journal to SVG for the README.

### Fixed
- Average capture counted losing trades, where MFE ÷ P&L explodes; it now uses winners only.

## [0.4.0] — 2026-12-09

### Added
- WPF app on .NET 9 with the Fluent theme, dark and light colours, SVG icon set, in-app confirmation dialog and toasts.
- Dashboard: KPI tiles, equity curve with drawdown, breakdowns by symbol, weekday, hour, tag and side, R histogram,
  period, symbol and tag filters.
- Trades: search, filters, a detail pane for tags, notes, initial risk, MFE/MAE and screenshot attachments.
- Import: drag-and-drop CSV with a preview of detected format, skipped rows and open positions; read-only download from
  Bybit and Binance with progress and cancel.
- Settings: theme, journal folder, stored keys; `--demo`, `--data` and `--screenshot` command-line options.

## [0.3.0] — 2026-12-09

### Added
- SQLite journal through EF Core with an initial migration, WAL mode, exact decimals and sortable times.
- Idempotent import on `(Source, ExternalId)`, filters, tag clean-up, content-addressed attachments.
- Read-only Bybit v5 closed P&L and Binance USD-M fill downloads with signed requests, cursor paging and 7-day windows.
- Secret store contract; DPAPI implementation in the app.

## [0.2.0] — 2026-12-09

### Added
- Summary statistics: win rate, profit factor, expectancy in money and R, max drawdown, streaks, MFE/MAE averages.
- Equity curve, breakdowns and R distribution.
- Chart geometry (nice ticks, scales, polylines) shared by the app and the preview tool.
- Deterministic demo journal.

## [0.1.0] — 2026-12-09

### Added
- Trade, tag, attachment and fill model.
- Position builder that turns fills into round trips with average cost and flips.
- RFC 4180 CSV reader with delimiter and BOM detection; importers for Binance futures trade history, Bybit closed P&L,
  OKX position history and a generic format.

[1.0.0]: https://github.com/stanisic-dev/trade-journal-desktop/compare/v0.5.0...v1.0.0
[0.5.0]: https://github.com/stanisic-dev/trade-journal-desktop/compare/v0.4.0...v0.5.0
[0.4.0]: https://github.com/stanisic-dev/trade-journal-desktop/compare/v0.3.0...v0.4.0
[0.3.0]: https://github.com/stanisic-dev/trade-journal-desktop/compare/v0.2.0...v0.3.0
[0.2.0]: https://github.com/stanisic-dev/trade-journal-desktop/compare/v0.1.0...v0.2.0
[0.1.0]: https://github.com/stanisic-dev/trade-journal-desktop/releases/tag/v0.1.0
