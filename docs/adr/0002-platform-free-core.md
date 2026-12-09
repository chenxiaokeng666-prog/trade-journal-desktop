# 2. A platform-free core holds every calculation

## Context

The WPF project cannot run on Linux CI runners, and view-model tests through WPF are slow and brittle. The numbers a
trader relies on (P&L, R, drawdown, breakdowns) must be testable everywhere.

## Decision

`TradeJournal.Core` targets plain `net9.0` and contains the model, importers, position builder, statistics and chart
geometry. It has no dependencies. Data access and exchange calls are separate projects; the app only arranges results.

## Consequences

- 98 tests run on Linux, macOS and Windows in under ten seconds.
- Chart tick choice lives in the core (`ChartMath`), so the README preview tool and the app draw identical axes.
- View models stay thin; there is little left in them to test beyond formatting.
