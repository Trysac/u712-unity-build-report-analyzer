# Implement build report analyzer as a single executable library

Status: accepted (generated, pending human review)

## Context

The utility must be distributed as a NuGet package but also provide a command-line interface. The template provides a single library project under src/ and the factory rules prohibit modifying the solution or adding new projects.

## Decision

Convert the existing library project to an executable by setting OutputType to Exe and adding a Program.cs entry point. The assembly remains referencable as a library, and the CLI can be run directly from the build output.

## Consequences

The package will contain an executable assembly, which is acceptable for this tool. The library API remains unchanged and can be used by other projects. Tests must launch the built executable as a separate process, which is facilitated by the project reference copying the exe into the test output directory.
