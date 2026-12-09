## What and why

<!-- One or two sentences. Link the issue if there is one. -->

## How I checked it

- [ ] `make verify` passes locally (format, build with warnings as errors, tests, coverage)
- [ ] New import behaviour has a fixture under `tests/TradeJournal.Core.Tests/Fixtures`
- [ ] Schema changes come with an EF Core migration (`dotnet ef migrations add … -p src/TradeJournal.Data`)
- [ ] UI changes checked in dark and light theme; CI screenshots attached
