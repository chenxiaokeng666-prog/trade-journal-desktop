# 7. README screenshots come from the app itself, rendered in CI

## Context

The UI is developed on a machine that cannot run WPF. Mock-ups drift from the real app and are not honest.

## Decision

The exe accepts `--screenshot <folder>`: it opens a temporary journal with the demo data, shows the window at
1440 × 900, renders each page in dark and light theme with `RenderTargetBitmap` and exits. The `windows-app` CI job and
the release job run it and upload the eight PNGs. A separate tool renders the core's report to SVG for platforms
without Windows.

## Consequences

- Every release carries pictures of exactly that build.
- The images in `docs/media` are labelled by origin: `app-*.png` from CI, `core-report-*` from the preview tool.
