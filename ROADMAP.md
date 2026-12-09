# Roadmap

Planned work, by milestone. Each line is an issue in `tools/gh-bootstrap.json` and `docs/milestones.md`.

## v1.1 — More sources

- OKX read-only API download.
- A column-mapping dialog for CSVs no importer recognises, remembered per header.
- MEXC and Bitget futures CSV importers.
- Bybit spot fills through the position builder.

## v1.2 — Review workflow

- A weekly review page: summary against the previous four weeks, biggest losers with notes and screenshots, untagged trades.
- Playbooks: a tag plus rules (risk, session, target), and a view of the journal without the trades that broke them.

## v2.0 — Trusted builds

- Signed exe and installer.
- Opt-in update check that verifies checksums before replacing anything.
- An Avalonia shell on macOS and Linux reusing Core, Data and Exchanges.

## Not planned

- Trading from the app. The journal only reads history; keys with trade or withdraw rights are not needed and should
  not be used.
- A cloud account or sync service. The journal is one file the user owns.
