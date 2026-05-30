---
description: "Task list for Batch WMA Audio Converter implementation"
---

# Tasks: Batch WMA Audio Converter

**Input**: Design documents from `specs/001-wma-batch-convert/`

**Prerequisites**: plan.md ✅, spec.md ✅, research.md ✅, data-model.md ✅, contracts/cli.md ✅

**Tests**: Included — TDD is NON-NEGOTIABLE per constitution Principle III. Write failing tests
before each implementation. Assert both success (`result.IsError == false`) and error paths.

**Organization**: Tasks grouped by user story. Each phase is independently testable.

## Format: `[ID] [P?] [Story?] Description`

- **[P]**: Can run in parallel with other [P] tasks in the same phase (different files, no intra-phase dependency)
- **[Story]**: User story phase label (US1–US4); omitted for Setup, Foundation, and Polish phases
- All file paths are relative to repository root

---

## Phase 1: Setup

**Purpose**: Solution scaffold, project structure, NuGet packages, CI coverage gate

- [x] T001 Create `WmaToMp3.sln`; scaffold 4 source projects (`WmaToMp3.Domain`, `WmaToMp3.Application`, `WmaToMp3.Infrastructure`, `WmaToMp3.Presentation`) in `src/` and 4 test projects in `tests/` — all targeting `net10.0`; add all to solution
- [x] T002 Configure project-to-project references: `Application→Domain`; `Infrastructure→Application,Domain`; `Presentation→Application,Domain`; each test project references its corresponding source project
- [x] T003 [P] Add NuGet packages to source projects per research.md: `ErrorOr 2.1.1` → Domain + Application; `FFMpegCore 5.4.0` + `TagLibSharp 2.3.0` → Infrastructure; `System.CommandLine 2.0.8` + `Microsoft.Extensions.Hosting` → Presentation
- [x] T004 [P] Add NuGet packages to all 4 test projects: `xUnit 2.x`, `NSubstitute 5.x`, `FluentAssertions 7.x`, `coverlet.collector`; add `ErrorOr 2.1.1` to Domain.Tests and Application.Tests
- [x] T005 Create `Directory.Build.props` at repository root configuring Coverlet 80% line+branch threshold for all test projects; create `global.json` pinning .NET 10 SDK

**Checkpoint**: `dotnet build` succeeds; `dotnet test` runs (0 tests, passes); coverage gate is wired

---

## Phase 2: Foundation (Blocking Prerequisites)

**Purpose**: All domain types, application interfaces, and error definitions that every user story
depends on. No user story implementation can begin until this phase is complete.

**⚠️ CRITICAL**: All subsequent phases depend on this phase being complete.

- [x] T006 [P] Create `AudioFormat.cs` (enum: `Mp3`, `Flac`) and `ConversionOutcome.cs` (enum: `Converted`, `Skipped`, `Failed`, `WouldConvert`, `WouldSkip`) in `src/WmaToMp3.Domain/Models/`
- [x] T007 [P] Write failing tests in `tests/WmaToMp3.Domain.Tests/Models/FilePathTests.cs` (success case; null/empty/whitespace → `Error.Validation`); implement `FilePath` readonly record struct with `Create(string)` → `ErrorOr<FilePath>` factory in `src/WmaToMp3.Domain/Models/FilePath.cs`
- [x] T008 [P] Write failing tests in `tests/WmaToMp3.Domain.Tests/Models/Mp3QualityTests.cs` (valid 128/192/256/320; invalid value → `Error.Validation`; default 192); implement `Mp3Quality` readonly record struct with `Create(int)` → `ErrorOr<Mp3Quality>` factory in `src/WmaToMp3.Domain/Models/Mp3Quality.cs`
- [x] T009 [P] Write failing tests in `tests/WmaToMp3.Domain.Tests/Models/FlacQualityTests.cs` (null = preserve; valid 44100/48000/96000 and 16/24; invalid values → `Error.Validation`); implement `FlacQuality` readonly record struct with `Create(int?, int?)` → `ErrorOr<FlacQuality>` factory in `src/WmaToMp3.Domain/Models/FlacQuality.cs`
- [x] T010 [P] Implement `AudioTag` readonly record with all nullable fields (Title, Artist, AlbumArtist, Album, TrackNumber, TrackCount, DiscNumber, DiscCount, Year, Genre, Comment, AlbumArt, AlbumArtMimeType) per data-model.md in `src/WmaToMp3.Domain/Models/AudioTag.cs`
- [x] T011 Implement `AudioFile` readonly record (SourcePath, StemName, ParentDir) with `OutputPath(AudioFormat)` computed method returning `FilePath` in `src/WmaToMp3.Domain/Models/AudioFile.cs`
- [x] T012 [P] Implement `ConversionRequest` readonly record (Source, Format, Quality as `AudioQuality`, OutputPath, Overwrite, IsDryRun) in `src/WmaToMp3.Domain/Models/ConversionRequest.cs`; implement `Mp3AudioQuality(Mp3Quality Value) : AudioQuality` and `FlacAudioQuality(FlacQuality Value) : AudioQuality` sealed records in `src/WmaToMp3.Domain/Models/AudioQuality.cs`
- [x] T013 [P] Implement `ConversionResult` readonly record (SourcePath, OutputPath?, Outcome, Reason?) in `src/WmaToMp3.Domain/Models/ConversionResult.cs`
- [x] T014 [P] Implement `BatchSummary` readonly record (TotalFound, Converted, Skipped, Failed, IsDryRun) with computed `ExitCode` property (0 if Failed==0, else 1) in `src/WmaToMp3.Domain/Models/BatchSummary.cs`
- [x] T015 [P] Implement `ConversionErrors` static class with all typed `static readonly Error` fields per data-model.md (SourceFile.NotFound, SourceFile.FormatUnsupported, SourceFile.ReadFailed, OutputFile.AlreadyExists, OutputFile.WriteFailed, Encoder.Failed, Tags.ReadFailed, Tags.WriteFailed) in `src/WmaToMp3.Domain/Errors/ConversionErrors.cs`
- [x] T016 [P] Implement `EncoderErrors` static class (`Encoder.NotFound`) in `src/WmaToMp3.Domain/Errors/EncoderErrors.cs`
- [x] T017 [P] Implement `ScanErrors` static class (`RootFolder.NotFound`, `RootFolder.AccessDenied`) in `src/WmaToMp3.Application/Errors/ScanErrors.cs`
- [x] T018 Implement `BatchConversionOptions` readonly record (RootFolder, Format, Mp3Quality?, FlacQuality?, Overwrite, IsDryRun) in `src/WmaToMp3.Application/UseCases/BatchConversionOptions.cs`; create all 7 application interfaces with XML doc comments in `src/WmaToMp3.Application/Interfaces/`: `IAudioConverter`, `IAudioFileScanner`, `IEncoderAvailabilityChecker`, `ITagReader`, `ITagWriter`, `IProgressReporter`, `IFileExistenceChecker`
- [x] T019 Create `InfrastructureDependencyInjection.cs` skeleton (empty `AddInfrastructure` extension method) in `src/WmaToMp3.Infrastructure/DependencyInjection/InfrastructureDependencyInjection.cs`
- [x] T053 [P] Implement `LocalFileExistenceChecker` in `src/WmaToMp3.Infrastructure/FileSystem/LocalFileExistenceChecker.cs`: wraps `System.IO.File.Exists`; returns `bool`; implements `IFileExistenceChecker`

**Checkpoint**: `dotnet build` succeeds across all projects; domain model tests (T007–T009) pass

---

## Phase 3: User Story 1 — Batch Convert Folder to MP3 (Priority: P1) 🎯 MVP

**Goal**: User points the tool at a folder; all WMA files are converted to MP3 with the specified
bitrate; all tags are copied; skip-existing is the default; per-file results and final summary
are printed to the console.

**Independent Test**: `wma-to-mp3 "C:\TestLib" --format mp3 --bitrate 192` on a folder with
nested WMA files produces sibling `.mp3` files with correct tags; re-running skips existing
outputs with a skip notice; `dotnet test` passes all US1 test suites.

### Tests for User Story 1

> **Write these tests FIRST and verify they FAIL before any implementation**

- [x] T020 [US1] Write `tests/WmaToMp3.Application.Tests/UseCases/BatchConvertUseCaseTests.cs`: stub all 5 interfaces via NSubstitute; assert encoder-check failure → `ErrorOr.IsError`; scan failure → `ErrorOr.IsError`; empty folder → `BatchSummary(0,0,0,0)`; single-file success → `BatchSummary(1,1,0,0)`; single-file converter failure → `BatchSummary(1,0,0,1)`
- [x] T021 [P] [US1] Write `tests/WmaToMp3.Infrastructure.Tests/Audio/FfmpegEncoderAvailabilityCheckerTests.cs`: FFmpeg path found → returns `Success`; FFmpeg missing → returns `EncoderErrors.Encoder.NotFound`
- [x] T022 [P] [US1] Write `tests/WmaToMp3.Infrastructure.Tests/FileSystem/LocalAudioFileScannerTests.cs`: folder with WMA files → returns correct `AudioFile` list; folder not found → `ScanErrors.RootFolder.NotFound`; empty folder → empty list; non-WMA files ignored; nested subfolder files included
- [x] T023 [P] [US1] Write `tests/WmaToMp3.Infrastructure.Tests/FileSystem/TagLibTagReaderTests.cs` and `TagLibTagWriterTests.cs`: read success → populated `AudioTag`; corrupt file → `ConversionErrors.Tags.ReadFailed`; write success → `ErrorOr<Success>`; write fails → `ConversionErrors.Tags.WriteFailed`
- [x] T024 [P] [US1] Write `tests/WmaToMp3.Infrastructure.Tests/Audio/FfmpegAudioConverterTests.cs` (MP3 path): encode success → `ConversionResult(Converted)`; output exists, no overwrite → `ConversionResult(Skipped)`; FFmpeg process fails → `ConversionResult(Failed)`; tag-write fails after encode → `ConversionResult(Failed)` + output file removed
- [x] T025 [P] [US1] Write `tests/WmaToMp3.Presentation.Tests/Commands/ConvertCommandTests.cs` (MP3 path, validation): missing `<source-folder>` → exit code 2; missing `--format` → exit code 2; `--format invalid` → exit code 2; `--bitrate 999` → exit code 2; valid MP3 args → use case invoked with correct `BatchConversionOptions`; batch failure → exit code 1

### Implementation for User Story 1

- [x] T026 [US1] Implement `FfmpegEncoderAvailabilityChecker` in `src/WmaToMp3.Infrastructure/Audio/FfmpegEncoderAvailabilityChecker.cs`: verify FFmpeg binary via `GlobalFFOptions`; catch `FFMpegNotFoundException` → return `EncoderErrors.Encoder.NotFound`; return `ErrorOr<Success>` on success
- [x] T027 [P] [US1] Implement `LocalAudioFileScanner` in `src/WmaToMp3.Infrastructure/FileSystem/LocalAudioFileScanner.cs`: `Directory.EnumerateFiles` recursive; `.wma` extension case-insensitive; missing folder → `ScanErrors.RootFolder.NotFound`; `UnauthorizedAccessException` → `ScanErrors.RootFolder.AccessDenied`; return `ErrorOr<IReadOnlyList<AudioFile>>`
- [x] T028 [P] [US1] Implement `TagLibTagReader` in `src/WmaToMp3.Infrastructure/FileSystem/TagLibTagReader.cs`: `TagLib.File.Create(path.Value)` → map all `Tag` fields to `AudioTag`; catch `CorruptFileException`, `UnsupportedFormatException` → `ConversionErrors.Tags.ReadFailed`; return `ErrorOr<AudioTag>`
- [x] T029 [P] [US1] Implement `TagLibTagWriter` in `src/WmaToMp3.Infrastructure/FileSystem/TagLibTagWriter.cs`: open output file with TagLib; map all non-null `AudioTag` fields onto `file.Tag`; call `file.Save()`; catch exceptions → `ConversionErrors.Tags.WriteFailed`; return `ErrorOr<Success>`
- [x] T030 [P] [US1] Implement `BatchConvertUseCase` in `src/WmaToMp3.Application/UseCases/BatchConvertUseCase.cs`: call `IEncoderAvailabilityChecker` → `IAudioFileScanner`; for each file build `ConversionRequest`; run `Parallel.ForEachAsync(MaxDegreeOfParallelism = Environment.ProcessorCount)` calling `IAudioConverter` then `IProgressReporter.Report`; aggregate results into `BatchSummary`; return `ErrorOr<BatchSummary>`
- [x] T031 [P] [US1] Implement `FfmpegAudioConverter` (MP3 path) in `src/WmaToMp3.Infrastructure/Audio/FfmpegAudioConverter.cs`: if output exists and `Overwrite=false` return `ConversionResult(Skipped)`; call `ITagReader`; run FFMpegCore with `Mp3Quality.BitrateKbps` audio bitrate argument; call `ITagWriter`; on tag-write failure delete partial output; catch `FFMpegException` → `ConversionErrors.Encoder.Failed`; return `Task<ErrorOr<ConversionResult>>`
- [x] T032 [P] [US1] Implement `ConsoleProgressReporter` in `src/WmaToMp3.Presentation/Output/ConsoleProgressReporter.cs`: format per-file output lines (✓ Converted / ⊘ Skipped / ✗ Failed) and batch summary banner per contracts/cli.md; thread-safe console writes using `lock`
- [x] T033 [US1] Implement `ConvertCommand` (MP3 path) in `src/WmaToMp3.Presentation/Commands/ConvertCommand.cs`: `System.CommandLine` `RootCommand` with `Argument<DirectoryInfo>` for `<source-folder>`, `Option<string>` for `--format`, `Option<int>` for `--bitrate` (default 192); validators V-001–V-004 per contracts/cli.md; `SetHandler` maps args to `BatchConversionOptions` and invokes `BatchConvertUseCase`; maps `BatchSummary.ExitCode` to process exit code
- [x] T034 [US1] Implement `Program.cs` (composition root) with `IHostBuilder`; call `services.AddInfrastructure()` and register `IProgressReporter → ConsoleProgressReporter`; resolve `ConvertCommand` and invoke; implement `InfrastructureDependencyInjection.AddInfrastructure()` registering all infrastructure services with appropriate lifetimes in `src/WmaToMp3.Infrastructure/DependencyInjection/InfrastructureDependencyInjection.cs`

**Checkpoint**: `wma-to-mp3 "C:\TestDir" --format mp3` converts all WMA files to MP3; all US1 tests pass; `dotnet test` coverage ≥ 80%

---

## Phase 4: User Story 2 — Batch Convert Folder to FLAC (Priority: P2)

**Goal**: `--format flac` produces sibling `.flac` files; optional `--sample-rate` and
`--bit-depth` set the output resolution; omitting them preserves source values; all tags copied.

**Independent Test**: `wma-to-mp3 "C:\TestLib" --format flac --sample-rate 48000 --bit-depth 24`
produces `.flac` files at the specified resolution with original tags; plain `--format flac`
preserves source resolution.

### Tests for User Story 2

- [X] T035 [P] [US2] Extend `tests/WmaToMp3.Infrastructure.Tests/Audio/FfmpegAudioConverterTests.cs` with FLAC path: `FlacQuality(null, null)` → FFMpegCore receives no sample-rate/bit-depth overrides; `FlacQuality(48000, 24)` → FFMpegCore receives correct arguments; encode success → `ConversionResult(Converted)`
- [X] T036 [P] [US2] Extend `tests/WmaToMp3.Presentation.Tests/Commands/ConvertCommandTests.cs` with FLAC path: `--format flac` no quality flags → `FlacQuality(null, null)`; `--sample-rate 48000 --bit-depth 24` → `FlacQuality(48000, 24)`; `--bitrate` with `--format flac` → exit code 2 (V-005); `--sample-rate` with `--format mp3` → exit code 2 (V-007); `--bit-depth` with `--format mp3` → exit code 2 (V-009)

### Implementation for User Story 2

- [X] T037 [US2] Extend `FfmpegAudioConverter` with FLAC codec path in `src/WmaToMp3.Infrastructure/Audio/FfmpegAudioConverter.cs`: when `Format == Flac`, apply `FlacQuality.SampleRateHz` (if non-null) and `FlacQuality.BitDepth` (if non-null) as FFMpegCore audio stream arguments; output extension `.flac`
- [X] T038 [US2] Extend `ConvertCommand` with FLAC options in `src/WmaToMp3.Presentation/Commands/ConvertCommand.cs`: add `--sample-rate` and `--bit-depth` options; add cross-format validators V-005–V-009 per contracts/cli.md; map to `BatchConversionOptions.FlacQuality`

**Checkpoint**: US1 + US2 both work independently; `--format flac` and `--format mp3` paths each produce correct output

---

## Phase 5: User Story 3 — Overwrite Existing Output Files (Priority: P3)

**Goal**: `--overwrite` flag causes existing output files to be replaced rather than skipped.
Without the flag, existing outputs are still skipped (established in US1).

**Independent Test**: Run tool twice; second run with `--overwrite` replaces outputs; second run
without `--overwrite` emits skip notices and leaves existing files unchanged.

### Tests for User Story 3

- [X] T039 [P] [US3] Extend `tests/WmaToMp3.Infrastructure.Tests/Audio/FfmpegAudioConverterTests.cs`: output exists + `ConversionRequest.Overwrite=true` → conversion proceeds → `ConversionResult(Converted)`; output exists + `Overwrite=false` → `ConversionResult(Skipped)` (regression guard)
- [X] T040 [P] [US3] Extend `tests/WmaToMp3.Presentation.Tests/Commands/ConvertCommandTests.cs`: `--overwrite` present → `BatchConversionOptions.Overwrite=true`; absent → `false`

### Implementation for User Story 3

- [X] T041 [US3] Verify overwrite path in `FfmpegAudioConverter` `src/WmaToMp3.Infrastructure/Audio/FfmpegAudioConverter.cs`: when `ConversionRequest.Overwrite=true` and output exists, skip the existence check and proceed with conversion (tests T039 drive this)
- [X] T042 [US3] Add `--overwrite` boolean flag option to `ConvertCommand` in `src/WmaToMp3.Presentation/Commands/ConvertCommand.cs`; wire to `BatchConversionOptions.Overwrite`

**Checkpoint**: All three run modes work: fresh convert, skip-existing (default), overwrite

---

## Phase 6: User Story 4 — Preview Batch Without Converting (Priority: P4)

**Goal**: `--dry-run` scans and reports predicted outcomes (WouldConvert/WouldSkip) without
modifying any files; summary shows "Dry-run complete (no files were modified)".

**Independent Test**: `wma-to-mp3 "C:\TestLib" --format mp3 --dry-run` on a folder with some
pre-existing outputs: no new files created; console lists every WMA file with predicted outcome;
summary counts match folder state; exit code is `0`.

### Tests for User Story 4

- [X] T043 [P] [US4] Extend `tests/WmaToMp3.Application.Tests/UseCases/BatchConvertUseCaseTests.cs` with dry-run: when `IsDryRun=true`, `IAudioConverter` is never called; 10 files (3 outputs exist) → `BatchSummary(10, 7, 3, 0, IsDryRun=true)`; `--overwrite + --dry-run` → `BatchSummary(10, 10, 0, 0, IsDryRun=true)`
- [X] T044 [P] [US4] Write `tests/WmaToMp3.Presentation.Tests/Output/ConsoleProgressReporterTests.cs`: `ConversionOutcome.WouldConvert` → outputs `~ Would` line; `ConversionOutcome.WouldSkip` → outputs `~ Skip` line; dry-run summary banner includes "no files were modified"
- [X] T045 [P] [US4] Extend `tests/WmaToMp3.Presentation.Tests/Commands/ConvertCommandTests.cs`: `--dry-run` present → `BatchConversionOptions.IsDryRun=true`; absent → `false`; `--dry-run` combined with `--overwrite` → both flags set correctly

### Implementation for User Story 4

- [X] T046 [US4] Implement dry-run path in `BatchConvertUseCase` `src/WmaToMp3.Application/UseCases/BatchConvertUseCase.cs`: when `BatchConversionOptions.IsDryRun=true`, call `IFileExistenceChecker.FileExists(outputPath)` per file → emit `ConversionResult(WouldSkip)` if true, `ConversionResult(WouldConvert)` if false; do NOT call `IAudioConverter`; set `BatchSummary.IsDryRun=true`
- [X] T047 [US4] Extend `ConsoleProgressReporter` with dry-run output in `src/WmaToMp3.Presentation/Output/ConsoleProgressReporter.cs`: `WouldConvert` → `~ Would` line; `WouldSkip` → `~ Skip` line; use dry-run summary banner per contracts/cli.md
- [X] T048 [US4] Add `--dry-run` boolean flag to `ConvertCommand` in `src/WmaToMp3.Presentation/Commands/ConvertCommand.cs`; wire to `BatchConversionOptions.IsDryRun`; update `SetHandler` to pass through correctly

**Checkpoint**: All 4 user stories independently testable and functional; dry-run produces no file changes

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Documentation, coverage gate verification, code hygiene, and quickstart validation

- [X] T049 [P] Add XML doc comments (`///`) to all 6 application interfaces in `src/WmaToMp3.Application/Interfaces/` and all `*Errors` static classes in `src/WmaToMp3.Domain/Errors/` and `src/WmaToMp3.Application/Errors/` per constitution requirement
- [X] T050 [P] Audit all production code for constitution compliance: no `async void` methods; no `static` mutable state; no magic strings (extract to `*Constants` classes where needed); no `try/catch` outside Infrastructure adapter boundary methods
- [X] T051 [P] Run `dotnet test /p:CollectCoverage=true /p:Threshold=80 /p:ThresholdType=line,branch`; identify and close any coverage gaps below threshold; add missing error-path tests where needed
- [X] T052 Run quickstart.md validation: `dotnet build --configuration Release`; `wma-to-mp3 --help` output matches contracts/cli.md argument schema; `wma-to-mp3 . --format mp3 --dry-run` completes with exit code 0

---

## Dependencies

Story completion order:

```
Phase 1 (Setup)
    └── Phase 2 (Foundation)
            └── Phase 3 (US1 — MP3) 🎯 MVP
                    ├── Phase 4 (US2 — FLAC)          [independent of US3, US4]
                    ├── Phase 5 (US3 — Overwrite)      [independent of US2, US4]
                    └── Phase 6 (US4 — Dry-Run)        [independent of US2, US3]
                            ↓
                        Phase 7 (Polish)
```

**Phases 4, 5, and 6 can all begin as soon as Phase 3 is complete**, and can be worked in any
order or in parallel by different developers.

---

## Parallel Execution Examples

**Phase 2 — Domain models (after T006+T007 complete):**

```
T008  T009  T010  T011  T012  T013  T014  T015  T016  T017  T018
 ↑     ↑     ↑     ↑     ↑     ↑     ↑     ↑     ↑     ↑     ↑
               All parallelizable after T006 + T007 are done
```

**Phase 3 — US1 tests (all parallel):**

```
T020  T021  T022  T023  T024  T025
 ↑     ↑     ↑     ↑     ↑     ↑
          All independent test files
```

**Phase 3 — US1 implementation (parallel, T034 last):**

```
T026  T027  T028  T029  T030  T031  T032  T033
 ↑     ↑     ↑     ↑     ↑     ↑     ↑     ↑
              All independent, then T034
```

**Phases 4, 5, 6 after Phase 3:**

```
Phase 4 (T035–T038) ─┐
Phase 5 (T039–T042) ─┼── All start after Phase 3 checkpoint
Phase 6 (T043–T048) ─┘
```

---

## Implementation Strategy

**MVP scope (Phase 1 + Phase 2 + Phase 3 only)** delivers a fully working batch WMA-to-MP3
converter with tag preservation, skip-existing default, per-file progress, and correct exit codes.
This is immediately usable after Phase 3 completes.

**Incremental delivery**:

1. Phases 1–3: Usable tool — MP3 conversion, tags, skip-existing, parallel processing
2. Phase 4: Add FLAC output support
3. Phase 5: Add `--overwrite` re-conversion workflow
4. Phase 6: Add `--dry-run` preview mode
5. Phase 7: Documentation, coverage gate, quickstart validation

**TDD discipline within each task**: For every implementation task, the corresponding test task
MUST be completed first (test written, confirmed to fail), then implement the minimum code to
make it pass, then refactor. Never write production code without a failing test.



