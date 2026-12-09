# 4. Rebuild round trips from fills with average cost

## Context

Binance exports and its API return fills, not trades. A journal needs one row per decision: from entering a position to
being flat again. Fills can scale in, scale out and flip direction in one order.

## Decision

`PositionBuilder` tracks each symbol from flat to flat. Adds move the average entry; reductions realise
`(price − average) × qty × direction`. A fill that crosses zero closes the trade and opens the next one with the
remainder, splitting its fee pro rata.

## Consequences

- Realised P&L matches the exchange's average-cost accounting; a property test checks that gross P&L equals sell
  notional minus buy notional over 200 random fill sequences.
- A position still open at the end of an export is reported, not imported; the next export picks it up.
- BNB-paid fees cannot be valued from the file and are counted as zero with a warning instead of a guess.
