# Project record

## Objective

Reads the build report in a Unity editor log and ranks size by asset and by type, compares two builds and enforces a size budget.

## Scope

- In scope: the public API `BuildReportParser`, `BuildReport`, `BuildAsset`, `BuildDiff`, `BuildDiffEntry`, `DiffStatus` and `BuildReportException`, plus the CLI entry point `Program.Main` (command name `unity-build-report`) in `src/Library.csproj`, as documented in [README.md](../README.md).
- In scope: plain-text Unity editor logs, `kb`/`mb`/`gb` size parsing with factor 1024, invariant-culture number parsing, size/type rankings, diff between two reports, and the CLI size budget with exit codes 0, 1 and 2.
- In scope: the `--top`, `--format text|json` and `--max-total` CLI options.
- Out of scope: running builds, editor windows, asset bundles and binary report files.
- Out of scope: external dependencies and network access; the code uses only the .NET base class library.
- Out of scope: publishing the package to a registry. Registry metadata and dry runs are prepared, but the package is not uploaded; installation is from the repository.

## Timeline

| Date | Event                                                 |
| ---- | ----------------------------------------------------- |
| 2026 | Repository created from the factory utility template. |

## Effort metrics

| Metric                  | Value               |
| ----------------------- | ------------------- |
| Tokens (input / output) | 4377780 / 121460    |
| Hours (human)           | pending measurement |
| Cost (USD)              | 0.2404              |
