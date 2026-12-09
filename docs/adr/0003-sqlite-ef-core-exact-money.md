# 3. SQLite through EF Core; exact money, sortable times, statistics in memory

## Context

A journal holds thousands of trades at most. Money must be exact. EF Core's SQLite provider stores `decimal` as text
and cannot compare `DateTimeOffset` values in SQL.

## Decision

- One SQLite file per journal, WAL mode, EF Core migrations from the first version.
- `decimal` stays `decimal` (TEXT in SQLite). Times use `DateTimeOffsetToBinaryConverter`, so date filters and ordering
  run in SQL.
- Filtering happens in SQL; every aggregate is computed in memory by `JournalStats`.

## Consequences

- No rounding drift: a test round-trips eight-decimal prices and fees exactly.
- Aggregating 10 000 trades in memory takes milliseconds; SQL aggregates would have needed `double` columns.
- Schema changes go through `dotnet ef migrations add`, and `JournalDatabase.OpenAsync` migrates on start.
