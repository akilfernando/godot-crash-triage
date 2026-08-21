# AGENTS.md - Developer & Agent Guidance for GodotCrashTriage

## Overview
`GodotCrashTriage` is a high-performance C# .NET 8 CLI utility and library for parsing, tokenizing, normalizing, and clustering Godot 4.x engine crash dumps and GDScript VM runtime errors.

## Repository Layout
- `src/GodotCrashTriage.Core/`: Domain models (`CrashReport`, `StackFrame`, `CrashCluster`, `TriageSummary`), interfaces (`ICrashParser`, `IStackNormalizer`, `ICrashClusterer`, `ITriageExporter`), parser, stack normalizer, tokenizer/clustering engine, and JSON/summary exporters.
- `src/GodotCrashTriage.Cli/`: Command line interface application built with `System.CommandLine`. Supports the `triage` command.
- `tests/GodotCrashTriage.Tests/`: xUnit test project containing unit tests for core services and end-to-end integration tests against sample crash logs.
- `samples/`: Synthetic crash logs representing distinct Godot 4 failure modes (SceneTree null dereference, GDScript VM runtime errors, Vulkan pipeline panic, Physics server thread crash, Audio driver deadlock, Native SIGSEGV, and mixed stack traces).

## Build & Test Commands
- **Build Solution**: `dotnet build`
- **Run Unit & Integration Tests**: `dotnet test`
- **Run CLI directly**: `dotnet run --project src/GodotCrashTriage.Cli/GodotCrashTriage.Cli.csproj -- triage --input samples/ --output output.json --threshold 0.7 --format json`

## Development Notes
- All code targets **.NET 8.0**.
- The core library has zero external dependencies beyond standard .NET libraries.
- The CLI uses `System.CommandLine`.
- Batch file processing in CLI handles invalid files gracefully without throwing terminating exceptions.
- Always execute `dotnet test` prior to submitting changes to confirm zero regressions.
