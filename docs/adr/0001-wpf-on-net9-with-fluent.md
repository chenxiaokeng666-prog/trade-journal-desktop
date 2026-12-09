# 1. WPF on .NET 9 with the Fluent theme

## Context

The app is a Windows desktop tool for traders. Candidates were WPF, WinUI 3, Avalonia and .NET MAUI. It must ship as a
single exe that runs without an installer, look current on Windows 11, and be buildable by GitHub Actions without
MSIX signing.

## Decision

WPF on .NET 9, with the built-in Fluent theme (`Application.ThemeMode`). MVVM through CommunityToolkit.Mvvm.

## Consequences

- WinUI 3 unpackaged needs the Windows App SDK runtime next to the exe and is awkward as a single file; WPF publishes
  as one self-contained exe.
- `ThemeMode` is marked experimental in .NET 9 (`WPF0001`); the warning is suppressed in the app project only.
- The UI is Windows-only. Everything that computes numbers sits in the cross-platform core (ADR 2), so a later
  Avalonia shell would reuse it unchanged.
