# Quickstart: Batch WMA Audio Converter

**Phase**: 1 — Design
**Date**: 2026-05-31

This guide covers building the project from source and running the converter for the first time.

---

## Prerequisites

| Requirement | Version | Notes                                               |
| ----------- | ------- | --------------------------------------------------- |
| .NET SDK    | 10.0+   | `dotnet --version` to verify                        |
| FFmpeg      | 6.0+    | Must be on system PATH; `ffmpeg -version` to verify |
| Git         | any     | For source checkout                                 |
| Windows     | 10+ x64 | Required; no cross-platform support                 |

### Install FFmpeg (if not already installed)

Using Winget:

```
winget install Gyan.FFmpeg
```

Or download from https://ffmpeg.org/download.html and add the `bin/` folder to your system PATH.

Verify:

```
ffmpeg -version
```

---

## Build

```powershell
# Clone the repository
git clone <repository-url>
cd wma-to-mp3-converter

# Restore NuGet packages
dotnet restore

# Build all projects
dotnet build --configuration Release
```

The compiled binary is at:

```
src/WmaToMp3.Presentation/bin/Release/net10.0/wma-to-mp3.exe
```

---

## Run Tests

```powershell
# Run all tests with coverage reporting
dotnet test --configuration Release /p:CollectCoverage=true /p:Threshold=80 /p:ThresholdType=line,branch
```

To run a single test project:

```powershell
dotnet test tests/WmaToMp3.Application.Tests
```

---

## First Conversion

**Convert a folder of WMA files to MP3 at 192 kbps (default):**

```
wma-to-mp3 "C:\Music\MyLibrary" --format mp3
```

**Preview first without converting (dry-run):**

```
wma-to-mp3 "C:\Music\MyLibrary" --format mp3 --dry-run
```

**Convert to high-quality MP3:**

```
wma-to-mp3 "C:\Music\MyLibrary" --format mp3 --bitrate 320
```

**Convert to lossless FLAC (preserve source resolution):**

```
wma-to-mp3 "C:\Music\MyLibrary" --format flac
```

**Re-run and overwrite existing output files:**

```
wma-to-mp3 "C:\Music\MyLibrary" --format mp3 --bitrate 320 --overwrite
```

See [contracts/cli.md](contracts/cli.md) for the full argument reference and exit code definitions.

---

## Solution Layout

```
WmaToMp3.sln
├── src/
│   ├── WmaToMp3.Domain/          # Value objects, domain models, error definitions
│   ├── WmaToMp3.Application/     # Use cases, interfaces
│   ├── WmaToMp3.Infrastructure/  # FFmpeg adapter, TagLib adapter, file system scanner
│   └── WmaToMp3.Presentation/    # CLI argument parsing, console output, Program.cs
└── tests/
    ├── WmaToMp3.Domain.Tests/
    ├── WmaToMp3.Application.Tests/
    ├── WmaToMp3.Infrastructure.Tests/
    └── WmaToMp3.Presentation.Tests/
```

See [data-model.md](data-model.md) for entity definitions and interface contracts.

---

## Key Design Notes

- **No exceptions in business logic** — all failable operations return `ErrorOr<T>`. The
  Infrastructure layer is the only place where external library exceptions are caught and
  converted to ErrorOr values.
- **Parallel conversion** — files are converted concurrently using all available CPU cores.
  Each file's failure is independent and does not interrupt other conversions.
- **Tags are always copied** — tag reading happens before encoding; tag writing happens after
  encoding. A tag-write failure after a successful encode is reported as a failed conversion
  and the incomplete output file is removed.
- **FFmpeg must be installed separately** — the application does not bundle FFmpeg. The startup
  check will report a clear error if FFmpeg is not found on PATH.
