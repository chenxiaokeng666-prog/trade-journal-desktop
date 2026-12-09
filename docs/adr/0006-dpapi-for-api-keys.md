# 6. Read-only API keys are sealed with DPAPI, outside the database

## Context

Downloading history needs an API key and secret. The journal database is a file users copy, back up and share for
review. A key in it would travel with it.

## Decision

Keys go through `ISecretStore`. On Windows, `DpapiSecretStore` seals them with `ProtectedData` (current-user scope plus
an app-specific entropy) into `secrets\*.bin`. The app asks for read-only keys and only calls read endpoints.
`ExchangeCredentials.ToString()` masks the key and never prints the secret; error messages never include either.

## Consequences

- A copied journal or secrets folder is useless on another account or machine; a file that fails to decrypt is
  treated as missing.
- "Remember the key" can be turned off; then the secret lives only in memory for that download.
- No cross-platform secret store yet; the core and tests use `InMemorySecretStore`.
