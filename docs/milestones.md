# Milestones

The machine-readable version of this file is `tools/gh-bootstrap.json`; it is used to create the labels, milestones and
issues on GitHub.

## v1.1 — More sources

OKX API, Bybit spot, MEXC and Bitget CSV, a mapping dialog for unknown CSVs.

| # | issue | labels |
| --- | --- | --- |
| 1 | OKX read-only API download for position history | `import` |
| 2 | Column mapping dialog for CSVs the importers do not recognise | `import`, `ui` |
| 3 | MEXC and Bitget futures CSV importers | `import`, `good first issue` |
| 4 | Bybit spot trade history through the position builder | `import`, `core` |

## v1.2 — Review workflow

Weekly review page, playbooks, rule checks against tags.

| # | issue | labels |
| --- | --- | --- |
| 5 | Weekly review page | `ui`, `core` |
| 6 | Playbooks: named setups with rules, and a check of each trade against them | `core`, `ui` |

## v2.0 — Trusted builds

Code signing, auto-update, a second shell on Avalonia.

| # | issue | labels |
| --- | --- | --- |
| 7 | Sign the exe and installer | `release`, `security` |
| 8 | Auto-update from GitHub Releases | `release` |
| 9 | Avalonia shell that reuses Core, Data and Exchanges | `ui` |

## Shipped

| version | what |
| --- | --- |
| 0.1.0 | Core model, CSV importers, position builder |
| 0.2.0 | Statistics, chart math, demo journal |
| 0.3.0 | SQLite journal and read-only exchange downloads |
| 0.4.0 | WPF app: dashboard, trades, import, settings |
| 0.5.0 | CI on three OSes, screenshots from the real exe, release workflow |
| 1.0.0 | Documentation, installer, first release |
