# Trysac.UnityBuildReportAnalyzer

Reads the build report in a Unity editor log and ranks size by asset and by type, compares two builds and enforces a size budget.

The package was tested on hand-written fixture logs and not on a log from a real Unity build; sizes in the log are rounded, so totals are approximate.

## Installation

The package is not published. Install from the repository:

```bash
git clone https://github.com/Trysac/u712-unity-build-report-analyzer.git
cd u712-unity-build-report-analyzer
dotnet build
```

The CLI is the `Program.Main` entry point of `src/Library.csproj` (package and namespace `Trysac.UnityBuildReportAnalyzer`). The project is built as a library, so invoke the CLI as an executable with:

```bash
dotnet run --project src/Library.csproj -c Cli --property:OutputType=Exe -- <log-file> [--top N] [--format text|json] [--max-total SIZE]
```

The command-line tool is called `unity-build-report`.

## Usage

### Library

```csharp
using System;
using System.IO;
using Trysac.UnityBuildReportAnalyzer;

string log = File.ReadAllText("editor.log");
BuildReport report = BuildReportParser.Parse(log);
foreach (BuildAsset asset in report.BySize(10))
{
    Console.WriteLine(asset);
}
```

### CLI

```bash
dotnet run --project src/Library.csproj -c Cli --property:OutputType=Exe -- tests/fixtures/build-report.log --top 10 --format text
```

Options:

- `--top N`: limits the number of ranked assets shown.
- `--format text|json`: text output or JSON output. Text output prints ranked assets and a total line; JSON contains `totalSizeBytes` and `assets`, each asset with `path`, `sizeBytes` and `percent`.
- `--max-total SIZE`: budget check; `SIZE` is a number with an optional `kb`, `mb` or `gb` unit.

Exit codes:

- `0`: success
- `1`: total size exceeds the `--max-total` budget
- `2`: missing file, directory instead of file, missing report, invalid size or invalid arguments

When `--max-total` is set and the total exceeds it, the CLI exits `1` with a message of the form `total size 60.0 mb exceeds the limit 50.0 mb`. Invalid arguments exit `2`; for example an unknown option prints `Unknown option: <name>`, a non-numeric `--top` prints `Invalid value for --top.`, and a `--format` other than `text` or `json` prints `Format must be 'text' or 'json'.`.

## Public API

- `BuildReportParser.Parse(string text)` returns a `BuildReport` from the last `Build Report` section of an editor log. It throws `ArgumentNullException` when `text` is null and `BuildReportException` with code `NO_BUILD_REPORT` and message `no build report found` when no section is present. Asset lines match `size unit percent% path`; units `kb`, `mb` and `gb` (case-insensitive) use factor 1024 and sizes are rounded to the nearest byte. Numbers are parsed with the invariant culture. An unsupported unit throws `BuildReportException` with code `INVALID_UNIT` and a message of the form `unsupported unit '<unit>'`.
- `BuildReport` exposes `Assets` in parse order and `TotalSizeBytes`, the sum of reported asset sizes (approximate because the log rounds sizes). `BySize(int top)` orders by size descending, then by path ordinal ascending; `top` of 0 or less returns all assets. `ByType()` groups assets by lower-case file extension, uses `(none)` for assets without an extension, and orders each group the same way.
- `BuildAsset` exposes `Path`, `SizeBytes`, `Percent` and `ToString()`.
- `BuildDiff.Compare(BuildReport before, BuildReport after)` returns `IReadOnlyList<BuildDiffEntry>` ordered by path ordinal. Each entry is `Added`, `Removed`, `Grown` or `Shrunk`; assets present in both with equal size are omitted. The sizes of a path listed more than once in a report are added up. `DifferenceBytes` is positive for added/grown and negative for removed/shrunk. Both arguments must be non-null.
- `BuildDiffEntry` exposes `Path`, `Status`, `DifferenceBytes` and `ToString()`. `DiffStatus` is the enum `Added`, `Removed`, `Grown`, `Shrunk`.
- `BuildReportException` exposes the machine-readable `Code` property and the `NoBuildReport()` factory method. Codes used are `BUILD_REPORT`, `NO_BUILD_REPORT` and `INVALID_UNIT`.

## Limits

- Only plain-text Unity editor logs are parsed; binary report files are out of scope.
- The whole log text is loaded into memory. There is no explicit input size limit; streaming input is not provided.
- Only lines matching the asset-line pattern are parsed; other lines are ignored. The parser reads the last `Build Report` header and scans the lines after it.
- Sizes come from rounded log values, so `TotalSizeBytes` and diffs are approximate.
- The library and CLI use only the .NET base class library and contact no network or external service.
- The tool was tested on hand-written fixture logs, not on a log from a real Unity build.

## How to verify

Run the tests:

```bash
dotnet test Library.sln
```

Run the CLI on the included fixture:

```bash
dotnet run --project src/Library.csproj -c Cli --property:OutputType=Exe -- tests/fixtures/build-report.log --top 10 --format text
```

## Documentation

- [Architecture](docs/ARCHITECTURE.md)
- [Security](docs/SECURITY.md)
- [Testing](docs/TESTING.md)
- [Project](docs/PROJECT.md)
- [Stack](docs/STACK.md)

## License

MIT
