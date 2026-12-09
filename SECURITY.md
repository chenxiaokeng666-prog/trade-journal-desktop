# Security

## Reporting

Please report a vulnerability privately through GitHub's "Report a vulnerability" on this repository, or by mail to
stanisic.dev@gmail.com. Do not open a public issue. I answer within a week.

## What the app does with sensitive data

- **API keys** are sealed with Windows DPAPI for the current user (`secrets\*.bin` under `%LOCALAPPDATA%\TradeJournal`).
  They are not in the journal database, not in settings and not in logs. A file that fails to decrypt is treated as
  missing.
- Only **read-only keys** are needed. The app calls Bybit `GET /v5/position/closed-pnl` and Binance
  `GET /fapi/v1/userTrades`, nothing else. Create keys without trade or withdraw permission and, where the exchange
  offers it, restricted to your IP.
- Requests go only to `api.bybit.com` and `fapi.binance.com` over HTTPS. There is no telemetry and no update check.
- **Attachments** are copied into the journal folder; only image extensions are accepted, files over 25 MB are refused,
  and names are content hashes, so a file name from the user never becomes a path.
- **CSV files** are parsed as data. Notes and tags are shown as plain text.

## Supported versions

Only the latest release receives fixes.
