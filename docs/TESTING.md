# Testing

The test project is `tests/Library.Tests.csproj` (assembly `Trysac.UnityBuildReportAnalyzer.Tests`). Tests use xUnit and FsCheck. Test files:

- `tests/BuildReportParserTests.cs`: parser behavior: last `Build Report` section, size units with factor 1024, invariant-culture parsing (including under a culture such as `es-ES`), unsupported units (`INVALID_UNIT`), and missing report (`BuildReportException` with `NO_BUILD_REPORT` and message `no build report found`).
- `tests/BuildReportTests.cs`: `BuildReport.TotalSizeBytes`, `BySize(top)` ordering (size descending, then path ascending; `top` 0 or negative returns all), and `ByType()` grouping by lower-case extension with `(none)`.
- `tests/BuildDiffTests.cs`: `BuildDiff.Compare` produces `Added`, `Removed`, `Grown`, `Shrunk`, omits equal assets, and rejects null arguments.
- `tests/CliTests.cs`: starts the built CLI as a separate process on `tests/fixtures/build-report.log`; checks that output contains `Assets/Textures/hero.png` and exit code is 0. Also covers exit code 1 for a budget and exit code 2 for a missing file or report.
- `tests/ProgramTests.cs`: CLI argument parsing and exit codes for `--top`, `--format text|json`, and `--max-total`.

Fixtures: `tests/fixtures/build-report.log` (a log with a build report) and `tests/fixtures/no-report.log` (a log without one).

Run tests:

```bash
dotnet test Library.sln
```

No test uses the network or a remote service.
