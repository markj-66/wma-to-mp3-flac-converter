# WMA to MP3/FLAC Converter

A .NET 10 Windows console application that recursively scans a folder for WMA audio files and batch converts them to MP3 or FLAC. All metadata tags are preserved in the output files.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [FFmpeg](https://ffmpeg.org/download.html) — must be installed and available on your `PATH`

Verify FFmpeg is accessible:

```
ffmpeg -version
```

## Build

```
dotnet build WmaToMp3.slnx --configuration Release
```

## Run

### Usage

```
dotnet run --project src/WmaToMp3.Presentation -- <source-folder> --format <mp3|flac> [options]
```

### Options

| Option                 | Description                                               | Default          |
| ---------------------- | --------------------------------------------------------- | ---------------- |
| `<source-folder>`      | Root folder to scan recursively for WMA files             | _(required)_     |
| `--format <mp3\|flac>` | Output format                                             | _(required)_     |
| `--bitrate <kbps>`     | MP3 bitrate: `128`, `192`, `256`, `320`                   | `192`            |
| `--sample-rate <hz>`   | FLAC sample rate: `44100`, `48000`, `96000`               | preserves source |
| `--bit-depth <bits>`   | FLAC bit depth: `16`, `24`                                | preserves source |
| `--overwrite`          | Replace existing output files instead of skipping         | `false`          |
| `--dry-run`            | Preview what would be converted without writing any files | `false`          |

### Examples

**Convert a folder to MP3 at 192 kbps:**

```
dotnet run --project src/WmaToMp3.Presentation -- "C:\Music\Library" --format mp3
```

**Convert to MP3 at 320 kbps, overwriting existing outputs:**

```
dotnet run --project src/WmaToMp3.Presentation -- "C:\Music\Library" --format mp3 --bitrate 320 --overwrite
```

**Convert to FLAC at 48 kHz / 24-bit:**

```
dotnet run --project src/WmaToMp3.Presentation -- "C:\Music\Library" --format flac --sample-rate 48000 --bit-depth 24
```

**Preview what would be converted without modifying any files:**

```
dotnet run --project src/WmaToMp3.Presentation -- "C:\Music\Library" --format mp3 --dry-run
```

### Console output

Each file prints a result as it completes:

```
  ✓ Converted: C:\Music\Library\Artist\song.mp3
  ⊘ Skipped:   C:\Music\Library\Artist\song.wma — output exists
  ✗ Failed:    C:\Music\Library\Artist\song.wma — Encoder process failed
  ~ Would convert: C:\Music\Library\Artist\song.wma     [dry-run]
  ~ Would skip:    C:\Music\Library\Artist\song.wma     [dry-run]
```

A summary is printed on completion:

```
─────────────────────────────────────────────────────
  Conversion complete
  Files found:            42
  Successfully converted: 40
  Skipped (existing):      1
  Failed:                  1
─────────────────────────────────────────────────────
```

### Exit codes

| Code | Meaning                                                                           |
| ---- | --------------------------------------------------------------------------------- |
| `0`  | All files converted or skipped successfully                                       |
| `1`  | Batch completed but at least one file failed                                      |
| `2`  | Fatal error — invalid arguments, source folder not found, or FFmpeg not available |

## Run tests

```
dotnet test WmaToMp3.slnx
```

## Project structure

```
src/
  WmaToMp3.Domain/          # Value objects, domain models, typed errors
  WmaToMp3.Application/     # Use cases and interfaces
  WmaToMp3.Infrastructure/  # FFmpeg + TagLib adapters, file system I/O
  WmaToMp3.Presentation/    # CLI entry point (System.CommandLine)
tests/
  WmaToMp3.Domain.Tests/
  WmaToMp3.Application.Tests/
  WmaToMp3.Infrastructure.Tests/
  WmaToMp3.Presentation.Tests/
```
