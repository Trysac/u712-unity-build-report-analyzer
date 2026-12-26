# Security

## Threat model

### Defended

- The tool processes local plain-text Unity editor logs only. It contacts no network or external service.
- Input is a log file chosen by the user; the tool does not read secrets or write files other than its output on standard output.
- The parser is linear in input length and uses anchored regular expressions (`^...$`) with no backtracking constructs.
- A missing `Build Report` section is reported as `BuildReportException` with code `NO_BUILD_REPORT` and message `no build report found`, not as an unhandled parser failure.
- An unsupported size unit is reported as `BuildReportException` with code `INVALID_UNIT`, not as an unhandled parser failure.
- A path that is a directory or a missing file is reported by the CLI with exit code 2 and a message on standard output (`Not a log file but a folder: ...`, `File not found: ...`, `Error reading file: ...`).

### Not defended

- There is no explicit cap on input size: the whole log text is read into memory (`File.ReadAllText`) and split into lines, so a very large or hostile log can exhaust memory.
- Binary report files are not supported.
- Lines that do not match the asset-line pattern are ignored; the tool does not validate the log against a full grammar.
- Asset paths from the log are printed in text output as-is; the tool does not interpret or sanitize them for a particular terminal or shell.
- There is no authentication, authorization, sandboxing or privilege separation.

## Reporting Vulnerabilities

Please report security issues via the repository's private vulnerability reporting.
