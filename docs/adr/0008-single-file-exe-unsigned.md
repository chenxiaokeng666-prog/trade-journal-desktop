# 8. Ship a self-contained single-file exe, a zip and an installer; unsigned for now

## Context

Users should not need to install .NET. A code-signing certificate costs money and needs a hardware token or a
cloud signing service.

## Decision

`release.yml` publishes `win-x64`, self-contained, single file with compression, plus a zip and a per-user Inno Setup
installer (no admin rights). `SHA256SUMS.txt` is attached to every release and repeated in the release notes.

## Consequences

- Windows SmartScreen shows "unknown publisher" on first run; the README explains "More info → Run anyway" and how to
  check the hash with `Get-FileHash`.
- The exe is about 70 MB because it carries the runtime.
- Signing can be added later in the same job without changing the build.
