# Research: Batch WMA Audio Converter

**Phase**: 0 — Pre-design research
**Date**: 2026-05-31
**Resolves**: All NEEDS CLARIFICATION items from Technical Context

---

## 1. FFmpeg Wrapper Library

**Decision**: FFMpegCore 5.4.0

**NuGet package**: `FFMpegCore` v5.4.0

**Rationale**:
FFMpegCore provides a fluent API over FFmpeg processes, supports custom audio encoding arguments
(bitrate, sample rate, bit depth), and exposes process exit information via `FFMpegException`.
It is MIT-licensed, actively maintained, and compatible with .NET 10.

**Alternatives considered**:

- Xabe.FFmpeg — rejected: CC BY-NC-SA license prohibits commercial use without a paid licence.
- Raw `System.Diagnostics.Process` wrapper — rejected: loses the fluent API and codec enumeration
  benefits; equivalent maintenance burden without the ecosystem.

**Infrastructure adapter note**:
FFMpegCore throws exceptions on process failures and when FFmpeg is not installed. The
Infrastructure adapter MUST wrap all FFMpegCore calls in `try/catch` at the adapter boundary
and convert exceptions to typed `ErrorOr` error values before they can cross into the
Application layer. This is the sole justified use of `try/catch` in the codebase (see
Complexity Tracking in plan.md).

**Encoder detection**:
FFMpegCore raises `FFMpegNotFoundException` when the `ffmpeg` binary cannot be located via the
configured path or `PATH` environment variable. The Infrastructure adapter wraps this in a
startup check that returns `ErrorOr<Success>` with `EncoderErrors.Encoder.NotFound`.

---

## 2. Audio Tag Reading / Writing

**Decision**: TagLibSharp 2.3.0

**NuGet package**: `TagLibSharp` v2.3.0

**Rationale**:
TagLibSharp is the de-facto standard for .NET audio metadata. It reads WMA tags (ASF/WMA
container), writes ID3v2 tags to MP3, and writes Vorbis comment tags to FLAC — all supported
tag fields (title, artist, album artist, album, track, disc, year, genre, comment, album art)
are available through a unified `Tag` API. It targets .NET Standard 2.0 and is fully compatible
with .NET 10.

**Caveat**: The package was last published in 2022. No breaking changes are anticipated for
.NET 10 (Standard 2.0 target is stable), but the Infrastructure adapter should abstract this
behind `ITagReader` / `ITagWriter` so the implementation can be swapped without touching other
layers.

**Alternatives considered**:

- MetaFlac (CLI tool) — rejected: requires a second subprocess; FLAC-only.
- ATL (Audio Track Library) — viable alternative; comparable feature set but smaller ecosystem
  and less community documentation.

**Tag field mapping**: WMA → MP3 / FLAC

| WMA ASF tag field | TagLib property  | MP3 (ID3v2) | FLAC (Vorbis)          |
| ----------------- | ---------------- | ----------- | ---------------------- |
| WM/Title          | Tag.Title        | TIT2        | TITLE                  |
| Author            | Tag.Performers   | TPE1        | ARTIST                 |
| WM/AlbumArtist    | Tag.AlbumArtists | TPE2        | ALBUMARTIST            |
| WM/AlbumTitle     | Tag.Album        | TALB        | ALBUM                  |
| WM/TrackNumber    | Tag.Track        | TRCK        | TRACKNUMBER            |
| WM/PartOfSet      | Tag.Disc         | TPOS        | DISCNUMBER             |
| WM/Year           | Tag.Year         | TDRC        | DATE                   |
| WM/Genre          | Tag.Genres       | TCON        | GENRE                  |
| Description       | Tag.Comment      | COMM        | COMMENT                |
| WM/Picture        | Tag.Pictures     | APIC        | METADATA_BLOCK_PICTURE |

TagLibSharp handles this mapping transparently when writing to a different container format.

---

## 3. CLI Argument Parsing

**Decision**: System.CommandLine 2.0.8

**NuGet package**: `System.CommandLine` v2.0.8

**Rationale**:
System.CommandLine v2.0.x is the stable, GA release for .NET 8+/10. It supports required and
optional arguments, option aliases, custom validators, and async command handlers — all needed
for this project. It is Microsoft-maintained and has no additional runtime dependencies.

**Key API patterns used**:

- `RootCommand` with `Argument<DirectoryInfo>` for the positional folder path.
- `Option<string>` with `--format` alias and custom `ValidateArgument` validator for mp3/flac.
- `Option<string>` for `--bitrate`, `--sample-rate`, `--bit-depth` with format-specific
  cross-validation in the command handler.
- `Option<bool>` flags for `--overwrite` and `--dry-run`.
- `SetHandler(async (...) => ...)` for async command execution.

**Alternatives considered**:

- CommandLineParser — older, less idiomatic for .NET 10.
- Spectre.Console — excellent UX toolkit but heavier; System.CommandLine is sufficient for this
  project's output needs and keeps the dependency footprint minimal.

---

## 4. Error-as-Values Library

**Decision**: ErrorOr 2.1.1

**NuGet package**: `ErrorOr` v2.1.1

**Rationale**:
ErrorOr by Amichai Mantinband is the exact library referenced in the project constitution. It
provides `ErrorOr<T>` as the single return type for all failable operations, with a fluent API
matching the constitution's requirements: `Then`, `ThenAsync`, `Match`, `MatchFirst`, `FailIf`.
Compatible with .NET 10 (.NET 8+ target). MIT-licensed. Zero transitive dependencies.

**Key API methods**:

- `ErrorOr.From(value)` / `value.ToErrorOr()` — wrap a success value.
- `Error.Validation(code, description)` — create a validation error.
- `Error.NotFound(code, description)` — create a not-found error.
- `Error.Conflict(code, description)` — create a conflict (already-exists) error.
- `Error.Failure(code, description)` — create an unrecoverable failure error.
- `.Then(fn)` / `.ThenAsync(fn)` — chain the next operation if no error.
- `.MatchFirst(onValue, onError)` — pattern-match on first error (Presentation boundary).
- `.IsError` — check if the result is an error.
- `.Errors` — list of errors (supports multiple errors per result).

---

## 5. Parallel Async File Processing

**Decision**: `Parallel.ForEachAsync` with `ParallelOptions.MaxDegreeOfParallelism`

**Rationale**:
`Parallel.ForEachAsync` (available since .NET 6, stable in .NET 10) provides bounded concurrency
for async workloads with automatic scheduling. Setting `MaxDegreeOfParallelism =
Environment.ProcessorCount` saturates CPU cores without over-subscription.

Each conversion task captures its own `ErrorOr<ConversionResult>` independently. Because
failures are represented as values (not exceptions), one failing task cannot affect others —
there is no exception to propagate from a concurrent context. Results are accumulated in a
`ConcurrentBag<ConversionResult>` and ordered by the progress reporter as results arrive.

**Pattern**:

```
ParallelOptions → MaxDegreeOfParallelism = Environment.ProcessorCount
Parallel.ForEachAsync(audioFiles, options, async (file, ct) =>
{
    var result = await converter.ConvertAsync(request, ct);
    progressReporter.Report(result);
    bag.Add(result);
});
```

**Alternatives considered**:

- `Task.WhenAll` + `SemaphoreSlim` — viable but more manual; `Parallel.ForEachAsync` is the
  idiomatic .NET 10 approach.
- Channel-based producer/consumer — appropriate for streaming pipelines; overkill for a finite
  batch of discrete file-conversion tasks.

---

## 6. FFmpeg Availability Detection Strategy

**Decision**: Attempt a probe invocation via FFMpegCore at startup

**Rationale**:
FFMpegCore includes `FFMpeg.GetMediaInfo()` and related probe APIs. The cleanest startup check
is a lightweight `ffprobe` probe (part of the FFmpeg suite) or checking for the binary at the
configured path. The Infrastructure adapter calls `FFMpegCore.GlobalFFOptions.GetFFMpegBinaryPath()`
and verifies the file exists, then catches `FFMpegNotFoundException` on the first real call if
the binary disappears between the check and use. This satisfies FR-016 (startup detection).

**Note**: The Infrastructure adapter wraps this in try/catch (the justified adapter-boundary
exception), converting `FFMpegNotFoundException` to `EncoderErrors.Encoder.NotFound`.
