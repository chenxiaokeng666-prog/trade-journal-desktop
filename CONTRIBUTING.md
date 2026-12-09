# Contributing

## Setup

- .NET 9 SDK (`global.json` pins the feature band). Windows is needed only to run the WPF app.
- `dotnet tool restore` installs `dotnet-ef` and `reportgenerator` locally.

```bash
make verify        # format check, build with warnings as errors, tests with coverage, preview render
```

On Linux and macOS `make` uses `TradeJournal.Linux.slnf`, which leaves out the two Windows projects. On Windows,
build `TradeJournal.sln` and run the app with `dotnet run --project src/TradeJournal.App -- --demo`.

## Rules

- Anything that computes a number goes in `TradeJournal.Core` with a test. View models format and arrange; they do not
  calculate.
- Money is `decimal`. Never convert to `double` before the chart layer.
- A new import format needs a fixture under `tests/TradeJournal.Core.Tests/Fixtures` in the exchange's column layout with
  invented values, a detection test and a row in `docs/import-formats.md`. Never commit a real export.
- Schema changes: `dotnet ef migrations add <Name> --project src/TradeJournal.Data`, and a test that opens a journal
  created by the previous version.
- UI: colours only through the theme dictionaries (`DynamicResource`), icons from `Themes/Icons.xaml`, no `MessageBox`
  (use `Notifier.ConfirmAsync` and its toasts). Check both themes in the screenshots the CI job uploads.
- Warnings are errors. `dotnet format` decides formatting.

## Commits and pull requests

Conventional commits (`feat(core): …`, `fix(app): …`, `docs: …`), one logical change each. The pull request template
lists what CI checks and what it cannot check for you.
