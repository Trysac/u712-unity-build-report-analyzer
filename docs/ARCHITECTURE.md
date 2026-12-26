# Architecture

This project is a .NET library and CLI for analyzing Unity build reports from editor logs.

## Core Types

- `BuildReportParser`: static class that extracts the last `Build Report` section and parses asset lines using a regex with invariant culture. Size units `kb`, `mb`, `gb` use factor 1024; sizes are rounded to nearest byte from the decimal value. An unsupported unit raises `BuildReportException` with code `INVALID_UNIT`. A log without a `Build Report` header raises `BuildReportException` with code `NO_BUILD_REPORT`.
- `BuildReport`: immutable collection of `BuildAsset` with `Assets`, `TotalSizeBytes`, `BySize(top)` ordering (size descending, path ascending; 0 or negative returns all), and `ByType()` grouping by lower-case extension (`(none)` for no extension) with size-ordered assets.
- `BuildDiff`: static class comparing two `BuildReport` instances by path, yielding `Added`, `Removed`, `Grown`, `Shrunk` entries with byte differences. Equal assets are omitted. Results are ordered by path ordinal.
- `BuildAsset`: asset path, size in bytes and reported percentage.
- `BuildDiffEntry` and `DiffStatus`: one diff result per changed path.
- `BuildReportException`: base exception with a `Code` property; `NoBuildReport()` creates the `NO_BUILD_REPORT` case.

## CLI

The project is compiled as a library while remaining referencable as a library. The entry point (`Program.Main`) processes arguments, reads the log file, parses the report, optionally checks a total size budget, and outputs text or JSON.

Arguments: `<log-file> [--top N] [--format text|json] [--max-total SIZE]`.

Exit codes: 0 success, 1 budget exceeded, 2 errors.

## Design Decisions

- No external dependencies: only BCL APIs.
- Size parsing uses invariant culture to avoid culture-specific decimal separators.
- The CLI and library share the same assembly to avoid modifying the solution structure.

## Limitations

- Only plain-text editor logs are supported; binary report files are out of scope.
- Sizes in the log are rounded, so totals are approximate.
- The whole log is loaded into memory; there is no explicit input size limit.
