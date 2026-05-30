# Implementation Plan: Batch WMA Audio Converter

**Branch**: `001-wma-batch-convert` | **Date**: 2026-05-31 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/001-wma-batch-convert/spec.md`

## Summary

A Windows console application that recursively traverses a folder tree, locates all WMA audio
files, and converts them to MP3 or FLAC using a host-installed FFmpeg binary. The user specifies
the output format and quality settings (MP3 bitrate or FLAC sample-rate/bit-depth) via command-
line arguments. All metadata tags are preserved in the output. Conversion is parallel across CPU
cores. A `--dry-run` flag allows previewing what would be converted without modifying any files.

**Technical approach**: Four-project layered solution (Domain → Application → Infrastructure →
Presentation) with ErrorOr-based error propagation throughout. FFMpegCore wraps the FFmpeg
process; TagLibSharp handles tag reading/writing; System.CommandLine handles argument parsing.
Infrastructure adapters are the sole location for try/catch, converting external library
exceptions to typed ErrorOr values at the adapter boundary.

## Technical Context

**Language/Version**: C# 13 / .NET 10

**Primary Dependencies**:

- `ErrorOr` 2.1.1 — error-as-values library (constitution requirement)
- `FFMpegCore` 5.4.0 — FFmpeg process wrapper for audio transcoding
- `TagLibSharp` 2.3.0 — WMA tag reading, MP3/FLAC tag writing
- `System.CommandLine` 2.0.8 — CLI argument parsing
- `Microsoft.Extensions.DependencyInjection` — DI container
- `Microsoft.Extensions.Hosting` — host builder for DI composition root
- `xUnit` 2.x — test framework
- `NSubstitute` 5.x — mocking framework for interface stubs
- `coverlet.collector` — code coverage collection
- `FluentAssertions` 7.x — assertion library

**Storage**: Local file system only (WMA source files, MP3/FLAC output files). No database.

**Testing**: xUnit + NSubstitute (stubs/fakes) + Coverlet (≥80% coverage gate) + FluentAssertions

**Target Platform**: Windows 10+ console application (x64). FFmpeg must be separately installed
on the host and available on the system PATH or a configurable binary path.

**Project Type**: Console application (multi-project solution with 4 source + 4 test projects)

**Performance Goals**: Saturate available CPU cores during parallel conversion via
`Parallel.ForEachAsync` with `MaxDegreeOfParallelism = Environment.ProcessorCount`.
A 1,000-file library should be processed without degradation or resource exhaustion.

**Constraints**:

- Zero `try/catch` in Domain, Application, Presentation layers
- All failable methods return `ErrorOr<T>` (constitution requirement)
- ≥80% line and branch coverage enforced in CI via Coverlet threshold
- No `async void`, no static mutable state, no magic strings/numbers

**Scale/Scope**: Single-user local batch tool. Libraries of up to ~10,000 files are in scope.
No network I/O; no database; no persistent state between runs.

## Constitution Check

_Pre-design gate — evaluated against research findings. Re-evaluated post-Phase 1 design: ✅ all gates pass._

- [x] **I. Error Handling** — All Domain, Application, and Presentation code returns `ErrorOr<T>`.
      Infrastructure adapters wrap FFMpegCore and TagLibSharp calls in try/catch **at the adapter
      boundary only** and convert all exceptions to typed `ErrorOr` error values. This is the sole
      justified use of try/catch (see Complexity Tracking). No try/catch anywhere else.
- [x] **II. Layered Architecture** — Four separate `.csproj` projects enforce hard dependency
      boundaries. Presentation references Application/Domain only. Infrastructure references
      Application/Domain only. Program.cs is the sole composition root. No concrete cross-layer
      instantiation.
- [x] **III. TDD** — xUnit + NSubstitute + Coverlet. All domain and application tests use
      interface stubs; no real FFmpeg or file system in unit tests. Coverage threshold ≥80%
      enforced via `<ThresholdType>line,branch</ThresholdType>` in coverlet settings.
- [x] **IV. Immutability** — All domain value objects are `readonly record struct`. All
      application contracts are `readonly record`. No static mutable state. All async methods
      return `Task<ErrorOr<T>>` or `ValueTask<ErrorOr<T>>`. Constants in `*Constants` classes.
- [x] **V. DI** — `Microsoft.Extensions.DependencyInjection` with IHost. All services registered
      in `InfrastructureDependencyInjection.AddInfrastructure()` extension and wired in
      `Program.cs`. Constructor injection only.

## Project Structure

### Documentation (this feature)

```text
specs/001-wma-batch-convert/
├── plan.md              # This file
├── research.md          # Phase 0 output
├── data-model.md        # Phase 1 output
├── quickstart.md        # Phase 1 output
├── contracts/           # Phase 1 output
│   └── cli.md           # CLI argument contract
└── tasks.md             # Phase 2 output (/speckit.tasks — NOT created here)
```

### Source Code (repository root)

```text
WmaToMp3.sln
src/
├── WmaToMp3.Domain/
│   ├── Models/
│   │   ├── AudioFile.cs              # readonly record
│   │   ├── AudioFormat.cs            # enum: Mp3, Flac
│   │   ├── AudioTag.cs               # readonly record
│   │   ├── BatchSummary.cs           # readonly record
│   │   ├── ConversionOutcome.cs      # enum: Converted, Skipped, Failed, WouldConvert, WouldSkip
│   │   ├── ConversionRequest.cs      # readonly record
│   │   ├── ConversionResult.cs       # readonly record
│   │   ├── FilePath.cs               # readonly record struct (validated)
│   │   ├── FlacQuality.cs            # readonly record struct
│   │   └── Mp3Quality.cs             # readonly record struct
│   └── Errors/
│       ├── ConversionErrors.cs
│       └── EncoderErrors.cs
│
├── WmaToMp3.Application/
│   ├── UseCases/
│   │   └── BatchConvertUseCase.cs
│   ├── Interfaces/
│   │   ├── IAudioConverter.cs
│   │   ├── IAudioFileScanner.cs
│   │   ├── IEncoderAvailabilityChecker.cs
│   │   ├── IProgressReporter.cs
│   │   ├── ITagReader.cs
│   │   └── ITagWriter.cs
│   └── Errors/
│       └── ScanErrors.cs
│
├── WmaToMp3.Infrastructure/
│   ├── Audio/
│   │   ├── FfmpegAudioConverter.cs
│   │   └── FfmpegEncoderAvailabilityChecker.cs
│   ├── FileSystem/
│   │   ├── LocalAudioFileScanner.cs
│   │   ├── TagLibTagReader.cs
│   │   └── TagLibTagWriter.cs
│   └── DependencyInjection/
│       └── InfrastructureDependencyInjection.cs
│
└── WmaToMp3.Presentation/
    ├── Commands/
    │   └── ConvertCommand.cs
    ├── Output/
    │   └── ConsoleProgressReporter.cs
    └── Program.cs

tests/
├── WmaToMp3.Domain.Tests/
│   └── Models/
│       ├── FilePathTests.cs
│       ├── Mp3QualityTests.cs
│       └── FlacQualityTests.cs
├── WmaToMp3.Application.Tests/
│   └── UseCases/
│       └── BatchConvertUseCaseTests.cs
├── WmaToMp3.Infrastructure.Tests/
│   ├── Audio/
│   │   ├── FfmpegAudioConverterTests.cs
│   │   └── FfmpegEncoderAvailabilityCheckerTests.cs
│   └── FileSystem/
│       ├── LocalAudioFileScannerTests.cs
│       ├── TagLibTagReaderTests.cs
│       └── TagLibTagWriterTests.cs
└── WmaToMp3.Presentation.Tests/
    └── Commands/
        └── ConvertCommandTests.cs
```

**Structure Decision**: Single solution with four source projects and four test projects,
mirroring the constitution's four-layer architecture. Each layer is a separate `.csproj`
with project references enforcing the one-directional dependency rule. Tests mirror source
project structure 1:1.

## Complexity Tracking

| Justified Exception                                                          | Why Needed                                                                                                                                                                                                                                             | Simpler Alternative Rejected Because                                                                                                                                                                                                                                                                                      |
| ---------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `try/catch` in `FfmpegAudioConverter` and `FfmpegEncoderAvailabilityChecker` | FFMpegCore (external NuGet library) throws `FFMpegException` and `FFMpegNotFoundException` on process failure and missing binary. These exceptions must be caught at the adapter boundary and converted to `ErrorOr` before crossing into Application. | Removing these try/catch blocks would cause unhandled exceptions to propagate through Application and Presentation layers, violating the ErrorOr contract everywhere else. Using a process-level wrapper that returns exit codes instead of exceptions would require reimplementing FFMpegCore's full codec/argument API. |
| `try/catch` in `TagLibTagReader` and `TagLibTagWriter`                       | TagLibSharp throws `CorruptFileException` and `UnsupportedFormatException` on malformed files. Must be caught at adapter boundary.                                                                                                                     | Same rationale as above — external library contract cannot be changed.                                                                                                                                                                                                                                                    |
