# Data Model: Batch WMA Audio Converter

**Phase**: 1 — Design
**Date**: 2026-05-31
**Source**: [spec.md](spec.md) + [research.md](research.md)

All domain types live in `WmaToMp3.Domain`. All types are immutable per constitution
Principle IV. Value objects are `readonly record struct`; aggregate records are `readonly record`.

---

## Value Objects (`WmaToMp3.Domain/Models/`)

### `FilePath`

```
readonly record struct FilePath
```

Wraps a non-empty, non-whitespace file or directory path string. Validates at construction.

| Property | Type   | Constraint                          |
| -------- | ------ | ----------------------------------- |
| Value    | string | Non-null, non-empty, non-whitespace |

**Validation**: Returns `Error.Validation` via a static factory `FilePath.Create(string)` →
`ErrorOr<FilePath>` if the value is null or whitespace.

**Usage**: Source file path, output file path, root folder path.

---

### `Mp3Quality`

```
readonly record struct Mp3Quality
```

Represents the quality settings for an MP3 conversion output.

| Property    | Type | Constraint                 | Default |
| ----------- | ---- | -------------------------- | ------- |
| BitrateKbps | int  | One of: 128, 192, 256, 320 | 192     |

**Validation**: Static factory `Mp3Quality.Create(int bitrateKbps)` → `ErrorOr<Mp3Quality>`.
Returns `Error.Validation` for values outside the allowed set.

---

### `FlacQuality`

```
readonly record struct FlacQuality
```

Represents the quality settings for a FLAC conversion output.

| Property     | Type | Constraint                                  | Default         |
| ------------ | ---- | ------------------------------------------- | --------------- |
| SampleRateHz | int? | null (preserve source) or 44100/48000/96000 | null (preserve) |
| BitDepth     | int? | null (preserve source) or 16/24             | null (preserve) |

**Validation**: Static factory `FlacQuality.Create(int? sampleRate, int? bitDepth)` →
`ErrorOr<FlacQuality>`. Returns `Error.Validation` for out-of-set values.
Both properties may be null simultaneously (full source-preservation mode).

---

## Enumerations

### `AudioFormat`

```csharp
enum AudioFormat { Mp3, Flac }
```

Represents the target output format. Drives quality argument selection and output file extension.

| Value | Output extension |
| ----- | ---------------- |
| Mp3   | `.mp3`           |
| Flac  | `.flac`          |

---

### `ConversionOutcome`

```csharp
enum ConversionOutcome
{
    Converted,      // File was successfully converted
    Skipped,        // Output already existed and --overwrite was not set
    Failed,         // Conversion attempt failed
    WouldConvert,   // Dry-run: file would be converted
    WouldSkip       // Dry-run: file would be skipped (output already exists)
}
```

The `WouldConvert` and `WouldSkip` values are used exclusively in `--dry-run` mode.

---

## Domain Records (`WmaToMp3.Domain/Models/`)

### `AudioFile`

```
readonly record AudioFile
```

Represents a WMA source file discovered during folder traversal.

| Property   | Type     | Description                                                 |
| ---------- | -------- | ----------------------------------------------------------- |
| SourcePath | FilePath | Full path to the source WMA file                            |
| StemName   | string   | Filename without extension (used to derive output filename) |
| ParentDir  | FilePath | Absolute path of the folder containing the source file      |

**Derived**: `OutputPath(AudioFormat format)` — returns `FilePath` combining `ParentDir`,
`StemName`, and the format extension.

---

### `AudioQuality`

```
abstract record AudioQuality
```

Sealed discriminated union base type for format-specific quality settings. Used as the type of
`ConversionRequest.Quality` to provide compile-time type safety. The concrete subtype is
determined by the `Format` field on `ConversionRequest`.

| Subtype            | Wraps         | Used when                    |
| ------------------ | ------------- | ---------------------------- |
| `Mp3AudioQuality`  | `Mp3Quality`  | `Format == AudioFormat.Mp3`  |
| `FlacAudioQuality` | `FlacQuality` | `Format == AudioFormat.Flac` |

Both subtypes are `sealed record` types. The Application layer constructs the correct subtype
before building a `ConversionRequest`; Infrastructure adapters pattern-match on the concrete type.

---

### `ConversionRequest`

```
readonly record ConversionRequest
```

Encapsulates all parameters for a single file conversion operation.

| Property   | Type         | Description                                                              |
| ---------- | ------------ | ------------------------------------------------------------------------ |
| Source     | AudioFile    | The source WMA file                                                      |
| Format     | AudioFormat  | Target output format                                                     |
| Quality    | AudioQuality | Either `Mp3AudioQuality` or `FlacAudioQuality` (discriminated by Format) |
| OutputPath | FilePath     | Resolved full path for the output file                                   |
| Overwrite  | bool         | Whether to overwrite an existing output file                             |
| IsDryRun   | bool         | Whether this is a dry-run (no file modification)                         |

**Invariant**: `Quality` MUST be `Mp3AudioQuality` when `Format == AudioFormat.Mp3`, and
`FlacAudioQuality` when `Format == AudioFormat.Flac`. Enforced by static factory in the
Application layer.

---

### `ConversionResult`

```
readonly record ConversionResult
```

Represents the outcome of processing a single WMA file.

| Property   | Type              | Description                                             |
| ---------- | ----------------- | ------------------------------------------------------- |
| SourcePath | FilePath          | Path of the source WMA file                             |
| OutputPath | FilePath?         | Path of the output file (null if not produced)          |
| Outcome    | ConversionOutcome | Converted / Skipped / Failed / WouldConvert / WouldSkip |
| Reason     | string?           | Human-readable reason (non-null for Skipped and Failed) |

---

### `AudioTag`

```
readonly record AudioTag
```

Represents the complete set of metadata fields read from a source WMA file and written to the
output file. All fields are nullable — a missing tag is represented as null, not as an error.

| Property         | Type    | Corresponds to                              |
| ---------------- | ------- | ------------------------------------------- |
| Title            | string? | Track title                                 |
| Artist           | string? | Primary performing artist                   |
| AlbumArtist      | string? | Album-level artist (may differ)             |
| Album            | string? | Album title                                 |
| TrackNumber      | uint?   | Track position in album                     |
| TrackCount       | uint?   | Total tracks on disc                        |
| DiscNumber       | uint?   | Disc number in a multi-disc set             |
| DiscCount        | uint?   | Total discs in set                          |
| Year             | uint?   | Release year                                |
| Genre            | string? | Genre string                                |
| Comment          | string? | Free-text comment                           |
| AlbumArt         | byte[]? | Embedded album art image (raw bytes)        |
| AlbumArtMimeType | string? | MIME type of album art (e.g., "image/jpeg") |

---

### `BatchSummary`

```
readonly record BatchSummary
```

Aggregate result of a complete batch run, returned by `BatchConvertUseCase`.

| Property   | Type | Description                                                 |
| ---------- | ---- | ----------------------------------------------------------- |
| TotalFound | int  | Total WMA files discovered in the folder tree               |
| Converted  | int  | Files successfully converted (or WouldConvert in dry-run)   |
| Skipped    | int  | Files skipped — output existed, no overwrite (or WouldSkip) |
| Failed     | int  | Files that failed to convert (always 0 in dry-run)          |
| IsDryRun   | bool | Whether this was a dry-run batch                            |

**Derived**: `ExitCode` — computed property mapping outcomes to exit codes:

- 0 if `Failed == 0`
- 1 if `Failed > 0` and batch otherwise completed
- 2 is reserved for startup/argument errors and is never stored in BatchSummary

---

## Application Interfaces (`WmaToMp3.Application/Interfaces/`)

### `IEncoderAvailabilityChecker`

```csharp
/// <summary>
/// Checks that the required audio encoding component is installed and accessible.
/// Must be called once at application startup before any file scanning or conversion.
/// </summary>
ErrorOr<Success> CheckEncoderAvailable();
```

---

### `IAudioFileScanner`

```csharp
/// <summary>
/// Recursively scans the given root directory for WMA files.
/// </summary>
Task<ErrorOr<IReadOnlyList<AudioFile>>> ScanAsync(FilePath rootPath, CancellationToken ct = default);
```

---

### `ITagReader`

```csharp
/// <summary>
/// Reads all supported metadata tags from the specified audio file.
/// Returns an AudioTag with null fields for any missing tags.
/// </summary>
ErrorOr<AudioTag> ReadTags(FilePath sourcePath);
```

---

### `ITagWriter`

```csharp
/// <summary>
/// Writes the provided AudioTag to the output file at the given path.
/// </summary>
ErrorOr<Success> WriteTags(FilePath outputPath, AudioTag tags);
```

---

### `IAudioConverter`

```csharp
/// <summary>
/// Converts a single audio file per the supplied ConversionRequest.
/// In dry-run mode, performs all validation but makes no file system changes.
/// </summary>
Task<ErrorOr<ConversionResult>> ConvertAsync(ConversionRequest request, CancellationToken ct = default);
```

---

### `IProgressReporter`

```csharp
/// <summary>
/// Reports the outcome of a single file operation to the output channel (console).
/// Called from the Application layer after each file completes.
/// </summary>
void Report(ConversionResult result);
```

---

### `IFileExistenceChecker`

```csharp
/// <summary>
/// Checks whether a file exists at the given path without performing any I/O on its contents.
/// Used by BatchConvertUseCase in dry-run mode to predict WouldConvert / WouldSkip outcomes
/// without violating the Application layer's prohibition on direct file system access.
/// </summary>
bool FileExists(FilePath path);
```

---

## Error Definitions

### `ConversionErrors` (`WmaToMp3.Domain/Errors/ConversionErrors.cs`)

| Field                          | Category   | Code                                      | Trigger                                                   |
| ------------------------------ | ---------- | ----------------------------------------- | --------------------------------------------------------- |
| `SourceFile.NotFound`          | NotFound   | `Conversion.SourceFile.NotFound`          | WMA file does not exist at the expected path              |
| `SourceFile.FormatUnsupported` | Validation | `Conversion.SourceFile.FormatUnsupported` | File is not a valid WMA stream                            |
| `SourceFile.ReadFailed`        | Failure    | `Conversion.SourceFile.ReadFailed`        | I/O error or corrupt file reading source                  |
| `OutputFile.AlreadyExists`     | Conflict   | `Conversion.OutputFile.AlreadyExists`     | Output file exists and `--overwrite` not set              |
| `OutputFile.WriteFailed`       | Failure    | `Conversion.OutputFile.WriteFailed`       | I/O error or permission denied writing output             |
| `Encoder.Failed`               | Failure    | `Conversion.Encoder.Failed`               | FFmpeg process exited with non-zero code                  |
| `Tags.ReadFailed`              | Unexpected | `Conversion.Tags.ReadFailed`              | TagLibSharp failed to read tags (non-fatal to conversion) |
| `Tags.WriteFailed`             | Unexpected | `Conversion.Tags.WriteFailed`             | TagLibSharp failed to write tags to output                |

### `EncoderErrors` (`WmaToMp3.Domain/Errors/EncoderErrors.cs`)

| Field              | Category | Code               | Trigger                                    |
| ------------------ | -------- | ------------------ | ------------------------------------------ |
| `Encoder.NotFound` | Failure  | `Encoder.NotFound` | FFmpeg binary not found on host at startup |

### `ScanErrors` (`WmaToMp3.Application/Errors/ScanErrors.cs`)

| Field                     | Category | Code                           | Trigger                                     |
| ------------------------- | -------- | ------------------------------ | ------------------------------------------- |
| `RootFolder.NotFound`     | NotFound | `Scan.RootFolder.NotFound`     | The specified source folder does not exist  |
| `RootFolder.AccessDenied` | Failure  | `Scan.RootFolder.AccessDenied` | Insufficient permissions to read the folder |

---

## State Transitions

```
WMA File Discovery
    │
    ▼
[ AudioFile ] ──────────────────────────────────────────────────► ScanErrors (NotFound / AccessDenied)
    │
    ▼ (build ConversionRequest)
[ ConversionRequest ]
    │
    ├─ IsDryRun = true ──────────────────────────────────────────► ConversionResult(WouldConvert | WouldSkip)
    │
    └─ IsDryRun = false
           │
           ├─ Output exists & Overwrite = false ─────────────────► ConversionResult(Skipped)
           │
           ├─ Encode succeeds → WriteTags succeeds ──────────────► ConversionResult(Converted)
           │
           ├─ Encode fails ──────────────────────────────────────► ConversionResult(Failed)
           │
           └─ Encode succeeds → WriteTags fails ────────────────► ConversionResult(Failed, reason = tag write error)
```

Note: A tag-write failure after a successful encode counts as a `Failed` result, not `Converted`,
because the output file is in an incomplete state. The partially-written output file should be
deleted by the Infrastructure adapter in this case.

---

## Relationships

```
BatchConvertUseCase
    │ uses
    ├── IEncoderAvailabilityChecker (1 call at startup)
    ├── IAudioFileScanner            (1 call to get all AudioFiles)
    ├── IProgressReporter            (1 call per ConversionResult)
    └── IAudioConverter              (1 call per AudioFile, parallel)
            │ internally uses
            ├── ITagReader           (reads tags from WMA source)
            └── ITagWriter           (writes tags to output file)
```
