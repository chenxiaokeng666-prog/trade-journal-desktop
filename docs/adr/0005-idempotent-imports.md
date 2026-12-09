# 5. Imports are idempotent through stable external ids

## Context

Traders export overlapping date ranges and import the same file twice. Duplicates would corrupt every statistic.

## Decision

Every trade has `(Source, ExternalId)` with a unique index. External ids are the exchange's id where one exists (Bybit
order id, generic `id` column); otherwise a SHA-256 of the source, symbol, open time and the row or fill ids.

## Consequences

- Re-importing is harmless and reports "N already in the journal".
- Deleting a trade and importing the file again brings it back (without notes); the delete dialog says so.
- Two different exports of the same trade (CSV and API) are different sources and can both be imported; the README
  recommends picking one source per account.
