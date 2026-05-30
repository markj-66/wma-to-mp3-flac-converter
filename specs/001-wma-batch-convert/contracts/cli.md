# CLI Contract: Batch WMA Audio Converter

**Phase**: 1 — Design
**Date**: 2026-05-31
**Source**: [spec.md](../spec.md) FR-001–FR-004, FR-014–FR-015, FR-018–FR-019

---

## Command Syntax

```
wma-to-mp3 <source-folder> --format <mp3|flac> [options]
```

---

## Arguments

### `<source-folder>` _(required, positional)_

Absolute or relative path to the root folder to scan recursively for WMA files.

| Constraint | Detail                                                                                      |
| ---------- | ------------------------------------------------------------------------------------------- |
| Type       | Directory path (string)                                                                     |
| Required   | Yes                                                                                         |
| Validation | Must be a non-empty string. The directory must exist at runtime (validated pre-conversion). |

**Example**: `C:\Music\Library`

---

## Options

### `--format <mp3|flac>` _(required)_

Specifies the output audio format.

| Constraint       | Detail                                                                                                                                                                                                            |
| ---------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Type             | Enum string                                                                                                                                                                                                       |
| Allowed values   | `mp3`, `flac` (case-insensitive)                                                                                                                                                                                  |
| Required         | Yes                                                                                                                                                                                                               |
| Cross-validation | `--bitrate` is only valid when `--format mp3`. `--sample-rate` and `--bit-depth` are only valid when `--format flac`. Mixing format-specific options with the wrong format is a validation error (exit code `2`). |

---

### `--bitrate <kbps>` _(MP3 only, optional)_

Target bitrate for the MP3 output in kilobits per second.

| Constraint     | Detail                                          |
| -------------- | ----------------------------------------------- |
| Type           | Integer                                         |
| Allowed values | `128`, `192`, `256`, `320`                      |
| Required       | No                                              |
| Default        | `192`                                           |
| Invalid when   | `--format flac` is specified (validation error) |

**Examples**: `--bitrate 320`, `--bitrate 128`

---

### `--sample-rate <hz>` _(FLAC only, optional)_

Target sample rate for the FLAC output in Hz. If omitted, the source file's sample rate is preserved.

| Constraint     | Detail                                         |
| -------------- | ---------------------------------------------- |
| Type           | Integer                                        |
| Allowed values | `44100`, `48000`, `96000`                      |
| Required       | No                                             |
| Default        | Source file value (preserved)                  |
| Invalid when   | `--format mp3` is specified (validation error) |

**Examples**: `--sample-rate 44100`, `--sample-rate 48000`

---

### `--bit-depth <bits>` _(FLAC only, optional)_

Target bit depth for the FLAC output. If omitted, the source file's bit depth is preserved.

| Constraint     | Detail                                         |
| -------------- | ---------------------------------------------- |
| Type           | Integer                                        |
| Allowed values | `16`, `24`                                     |
| Required       | No                                             |
| Default        | Source file value (preserved)                  |
| Invalid when   | `--format mp3` is specified (validation error) |

**Examples**: `--bit-depth 16`, `--bit-depth 24`

---

### `--overwrite` _(optional flag)_

When present, existing output files are replaced. When absent, existing output files are skipped.

| Constraint      | Detail                                                                         |
| --------------- | ------------------------------------------------------------------------------ |
| Type            | Boolean flag                                                                   |
| Default         | `false` (skip existing)                                                        |
| Combinable with | `--dry-run` (dry-run shows all files as "would convert" when overwrite is set) |

---

### `--dry-run` _(optional flag)_

When present, the tool performs all validation and folder scanning but does not convert any files.
Reports predicted outcomes (would convert / would skip) and a summary. No files are created or
modified.

| Constraint      | Detail                                                                                         |
| --------------- | ---------------------------------------------------------------------------------------------- |
| Type            | Boolean flag                                                                                   |
| Default         | `false`                                                                                        |
| Combinable with | All other options (quality settings and `--overwrite` are evaluated logically but not applied) |

---

## Validation Rules (evaluated before any conversion)

All validation failures exit with code `2` and print a usage message. No files are converted.

| Rule ID | Condition                                      | Error message                                                                                      |
| ------- | ---------------------------------------------- | -------------------------------------------------------------------------------------------------- |
| V-001   | `<source-folder>` is missing                   | `Error: <source-folder> is required.`                                                              |
| V-002   | `--format` is missing                          | `Error: --format is required. Allowed values: mp3, flac`                                           |
| V-003   | `--format` value is not `mp3` or `flac`        | `Error: Invalid format '{value}'. Allowed values: mp3, flac`                                       |
| V-004   | `--bitrate` value is not 128/192/256/320       | `Error: Invalid bitrate '{value}'. Allowed values: 128, 192, 256, 320`                             |
| V-005   | `--bitrate` used with `--format flac`          | `Error: --bitrate is not valid for FLAC output. Use --sample-rate and --bit-depth instead.`        |
| V-006   | `--sample-rate` value is not 44100/48000/96000 | `Error: Invalid sample rate '{value}'. Allowed values: 44100, 48000, 96000`                        |
| V-007   | `--sample-rate` used with `--format mp3`       | `Error: --sample-rate is not valid for MP3 output. Use --bitrate instead.`                         |
| V-008   | `--bit-depth` value is not 16 or 24            | `Error: Invalid bit depth '{value}'. Allowed values: 16, 24`                                       |
| V-009   | `--bit-depth` used with `--format mp3`         | `Error: --bit-depth is not valid for MP3 output. Use --bitrate instead.`                           |
| V-010   | Encoder (FFmpeg) not found on host             | `Error: FFmpeg is not installed or not found on PATH. Install FFmpeg and ensure it is accessible.` |
| V-011   | `<source-folder>` does not exist on disk       | `Error: Source folder not found: '{path}'`                                                         |

---

## Exit Codes

| Code | Meaning                                                                                                                                                                            |
| ---- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `0`  | All WMA files were converted successfully or deliberately skipped (output already existed). Also used when `--dry-run` completes without startup errors, regardless of file count. |
| `1`  | Batch completed but at least one file-level conversion failure occurred.                                                                                                           |
| `2`  | Fatal startup or argument error — no conversion was attempted. Includes: invalid arguments, source folder not found, encoder not found.                                            |

---

## Console Output Format

### Per-file result line (written after each file completes)

```
✓ Converted  src\Artist\Album\track.wma → track.mp3
⊘ Skipped    src\Artist\Album\track.wma (output exists)
✗ Failed     src\Artist\Album\track.wma — Encoder process exited with code 1
~ Would      src\Artist\Album\track.wma → track.mp3          [dry-run]
~ Skip       src\Artist\Album\track.wma (output exists)       [dry-run]
```

### Batch summary (written on completion)

**Normal run:**

```
──────────────────────────────────────────────
 Conversion complete
 Found:      142 WMA files
 Converted:  139
 Skipped:      2  (output already existed)
 Failed:       1
──────────────────────────────────────────────
```

**Dry-run:**

```
──────────────────────────────────────────────
 Dry-run complete (no files were modified)
 Found:        142 WMA files
 Would convert: 140
 Would skip:      2  (output already exists)
──────────────────────────────────────────────
```

**Startup / argument error:**

```
Error: FFmpeg is not installed or not found on PATH.
Install FFmpeg and ensure 'ffmpeg.exe' is accessible via PATH.

Usage: wma-to-mp3 <source-folder> --format <mp3|flac> [options]
```

---

## Usage Examples

**Convert a music library to MP3 at 320 kbps:**

```
wma-to-mp3 "C:\Music\Library" --format mp3 --bitrate 320
```

**Convert to FLAC at 48 kHz / 24-bit:**

```
wma-to-mp3 "C:\Music\Library" --format flac --sample-rate 48000 --bit-depth 24
```

**Convert to FLAC preserving source resolution:**

```
wma-to-mp3 "C:\Music\Library" --format flac
```

**Preview what would be converted (no files written):**

```
wma-to-mp3 "C:\Music\Library" --format mp3 --bitrate 192 --dry-run
```

**Re-convert overwriting existing output files:**

```
wma-to-mp3 "C:\Music\Library" --format mp3 --bitrate 320 --overwrite
```
