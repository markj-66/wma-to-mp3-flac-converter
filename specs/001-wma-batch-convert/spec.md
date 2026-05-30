# Feature Specification: Batch WMA Audio Converter

**Feature Branch**: `001-wma-batch-convert`

**Created**: 2026-05-31

**Status**: Draft

**Input**: User description: "I want a .Net console application that I can use to batch convert wma format audio files to mp3 or flac format. The application must be able to be pointed at a folder and recursively traverse all subfolders, locate wma format files and convert them to mp3 for flac. It should take a command line that allows for the specification of the output format, i.e. mp3 or flac and the bit-rate or resolution of the converted file. It should name the converted file with the same name but set the file extension to indicate the output format. It should copy all tags to the converted file"

## User Scenarios & Testing _(mandatory)_

### User Story 1 - Batch Convert Folder to MP3 (Priority: P1)

A user has a music library containing WMA files spread across many nested folders. They want to
produce MP3 versions of those files at a specified bitrate without losing any of the original
metadata. They run the tool, point it at the library root, and every WMA file in every subfolder
is converted to an MP3 file in the same location with the same filename and the `.mp3` extension.
All tag information (artist, album, title, track number, year, genre, etc.) is carried over to
each output file.

**Why this priority**: This is the fundamental reason the application exists. Without this story
the tool delivers no value.

**Independent Test**: Point the tool at a test folder containing WMA files in nested subfolders,
specify MP3 output and a bitrate. Verify that every WMA file has a corresponding `.mp3` file in
the same folder, that each plays correctly, and that all original tags are present in the output.

**Acceptance Scenarios**:

1. **Given** a folder tree containing WMA files at multiple depths, **When** the user runs the
   tool with `--format mp3 --bitrate 192`, **Then** every WMA file has a sibling `.mp3` file
   with the same stem name and all original metadata tags preserved.
2. **Given** a WMA file with a full set of tags (title, artist, album, year, genre, track number,
   album art), **When** conversion completes, **Then** the output MP3 contains identical tag
   values for all fields that the MP3 format supports.
3. **Given** the tool is run twice against the same folder, **When** the output files already
   exist, **Then** they are skipped by default and a per-file skip notice is reported to the
   console.
4. **Given** a folder that contains no WMA files, **When** the tool is run, **Then** it completes
   successfully and reports that zero files were found.

---

### User Story 2 - Batch Convert Folder to FLAC (Priority: P2)

A user wants lossless copies of their WMA library. They run the same tool but specify FLAC as the
output format. They may optionally request a specific sample rate and bit depth, or allow the
converter to preserve the source file's resolution. Each WMA file is converted to a FLAC file
with the same name and `.flac` extension, and all tags are copied.

**Why this priority**: FLAC support is explicitly part of the stated requirement and represents
a distinct quality profile, but MP3 alone constitutes a usable release.

**Independent Test**: Point the tool at a test folder containing WMA files, specify FLAC output.
Verify that `.flac` files are produced, that they play correctly, that tags are present, and that
if a custom resolution was specified the output files reflect it.

**Acceptance Scenarios**:

1. **Given** a folder of WMA files, **When** the user runs the tool with `--format flac`,
   **Then** every WMA file has a sibling `.flac` file with the same stem name and all original
   tags preserved.
2. **Given** a WMA file recorded at 44,100 Hz / 16-bit, **When** no resolution override is
   specified, **Then** the FLAC output preserves the source's sample rate and bit depth.
3. **Given** the user specifies `--sample-rate 48000 --bit-depth 24`, **When** conversion
   completes, **Then** the FLAC output uses the specified resolution.

---

### User Story 3 - Overwrite Existing Output Files on Demand (Priority: P3)

A user has already run a conversion and wants to re-convert with different quality settings. They
run the tool again with an `--overwrite` flag so that existing output files are replaced rather
than skipped.

**Why this priority**: This is a convenience and workflow feature. Users can survive without it
by manually deleting outputs, but it significantly improves re-conversion workflows.

**Independent Test**: Run the tool against a folder that already has output files present. With
`--overwrite`, confirm that the existing files are replaced with freshly converted versions.
Without `--overwrite`, confirm the existing files are untouched and a skip notice is logged.

**Acceptance Scenarios**:

1. **Given** output files already exist, **When** `--overwrite` is supplied, **Then** each
   existing file is replaced with a freshly converted version and a per-file notice is reported.
2. **Given** output files already exist, **When** `--overwrite` is NOT supplied, **Then**
   existing files are skipped and a per-file skip notice is reported without error.

---

### User Story 4 - Preview Batch Without Converting (Dry-Run) (Priority: P4)

A user wants to verify what files would be converted before committing to a potentially
long-running batch. They pass `--dry-run` to the tool; it scans the folder tree, reports every
WMA file it would convert and which would be skipped (output already exists), then exits without
modifying any files.

**Why this priority**: Useful for large libraries where the user wants to confirm scope before a
slow conversion run. Does not block the core value of P1–P3.

**Independent Test**: Run the tool with `--dry-run` against a folder containing WMA files and
pre-existing output files. Verify that no new files are created, that the console lists each WMA
file with its predicted outcome, and that the summary counts match the actual folder state.

**Acceptance Scenarios**:

1. **Given** a folder with 10 WMA files, 3 of which already have converted counterparts,
   **When** `--dry-run` is specified, **Then** no new files are created, the console lists all
   10 files (7 as "would convert", 3 as "would skip"), and the summary reflects these counts.
2. **Given** `--dry-run` is combined with `--overwrite`, **When** the tool runs, **Then** no
   files are modified and all 10 files are listed as "would convert" (overwrite suppresses the
   "would skip" classification).

---

### Edge Cases

- What happens when the required audio encoding component is not installed on the host machine?
  The tool must detect this at startup, report the missing component with a clear actionable
  message, and exit with code `2` before scanning or converting any files.
- What happens when a WMA file is corrupted or unreadable? The tool must report a per-file error
  and continue processing the remaining files — it must not abort the entire batch.
- What happens when the user specifies an invalid bitrate value (e.g., a non-numeric string)?
  The tool must reject the argument before any conversion begins and display a usage message.
- What happens when the source folder does not exist? The tool must report the error and exit
  immediately without processing.
- What happens when the tool lacks write permission to the output location? The per-file failure
  must be reported clearly; remaining files must still be attempted.
- What happens when a WMA file has no tags at all? Conversion must still succeed; the output
  file will simply have no tags.
- What happens when a WMA file has the same stem name as an existing non-WMA file with the
  target extension? The existing file must be treated the same as any other existing output
  (skip or overwrite per the `--overwrite` flag).
- What happens when `--bit-depth` or `--sample-rate` is specified alongside `--format mp3`?
  The tool must report a validation error and exit before conversion begins.

## Requirements _(mandatory)_

### Functional Requirements

- **FR-001**: The tool MUST accept a required positional argument specifying the root folder path
  to scan for WMA files.
- **FR-002**: The tool MUST accept a required `--format` argument specifying the output format
  (`mp3` or `flac`). No other values are permitted.
- **FR-003**: When `--format mp3` is specified, the tool MUST accept a `--bitrate` argument
  (e.g., `128`, `192`, `256`, `320`). If omitted, the tool MUST default to `192`.
- **FR-004**: When `--format flac` is specified, the tool MUST optionally accept `--sample-rate`
  (e.g., `44100`, `48000`) and `--bit-depth` (e.g., `16`, `24`). If omitted, the source file's
  values are preserved.
- **FR-005**: The tool MUST recursively traverse the specified root folder and all subfolders to
  locate every file with the `.wma` extension (case-insensitive).
- **FR-006**: Each located WMA file MUST be converted to the specified output format and quality
  settings.
- **FR-007**: The output file MUST be placed in the same folder as its source WMA file.
- **FR-008**: The output file MUST be named with the same stem as the source WMA file and the
  file extension appropriate to the output format (`.mp3` or `.flac`).
- **FR-009**: All supported metadata tags present in the source WMA file MUST be written to the
  output file. Supported tag fields include at minimum: title, artist, album artist, album, track
  number, disc number, year, genre, comment, and embedded album art.
- **FR-010**: If an output file already exists and `--overwrite` has not been specified, the tool
  MUST skip that file and emit a per-file skip notice on the console.
- **FR-011**: If `--overwrite` is specified, the tool MUST replace any existing output file.
- **FR-012**: After each file is processed, the tool MUST output a single-line result to the
  console indicating the outcome: converted (with target path), skipped (with reason), or failed
  (with a brief error description). A per-file failure MUST NOT stop processing of remaining files.
- **FR-013**: On completion, the tool MUST print a summary reporting: total WMA files found,
  files successfully converted, files skipped (already existed), and files that failed.
- **FR-014**: The tool MUST validate all arguments before beginning any conversion. If any
  argument is invalid, the tool MUST print a usage message and exit with a non-zero exit code
  without converting any files.
- **FR-015**: The tool MUST use the following exit codes:
  - `0` — All WMA files were successfully converted or deliberately skipped (output already existed).
  - `1` — At least one file-level conversion failure occurred during an otherwise valid batch run.
  - `2` — A fatal startup or argument error prevented any conversion from beginning (invalid
    arguments, missing source folder, or encoder not found).
- **FR-016**: Before scanning for WMA files, the tool MUST verify that the required audio
  encoding component is available on the host. If it is not found, the tool MUST report a clear,
  actionable error message and exit with code `2` without performing any file system operations.
- **FR-017**: The tool MUST convert multiple WMA files concurrently, using available CPU cores.
  The degree of parallelism MUST be managed automatically by the tool without requiring a
  user-configurable argument. Per-file error isolation MUST be maintained across all concurrent
  operations.
- **FR-018**: The tool MUST support a `--dry-run` flag. When specified, the tool performs all
  validation and folder-scanning steps but does NOT convert any files. It MUST output the list
  of WMA files that would be converted and those that would be skipped.
- **FR-019**: In `--dry-run` mode, the tool MUST print a summary indicating: total WMA files
  found, files that would be converted, and files that would be skipped (output already exists).
  The exit code in dry-run mode MUST be `0` if no startup errors were encountered, regardless
  of how many files were found.

### Key Entities

- **AudioFile**: Represents a single WMA file discovered during folder traversal. Key attributes:
  full file path, stem name, parent folder path.
- **ConversionRequest**: Represents the complete set of parameters for converting one audio file:
  source path, target format, quality settings (bitrate or sample rate / bit depth), output path,
  overwrite flag.
- **ConversionResult**: Represents the outcome of a single file conversion: whether it succeeded,
  was skipped, or failed, and a human-readable reason in the failure or skip case.
- **BatchSummary**: Aggregate result of a complete batch run: counts of found, converted, skipped,
  and failed files.
- **AudioTag**: Represents the collection of metadata tag fields read from a source file and to
  be written to the output file.

## Success Criteria _(mandatory)_

### Measurable Outcomes

- **SC-001**: A folder tree containing 100 WMA files at 5 levels of nesting is fully processed
  without manual intervention; every WMA file produces a corresponding output file (or a logged
  skip/failure notice).
- **SC-002**: All metadata tags present in a source WMA file (title, artist, album, track number,
  year, genre, album art) are verified to be present and correct in the converted file.
- **SC-003**: A single file-level conversion failure does not prevent any other file in the batch
  from being processed; the batch summary accurately reflects the actual outcome of every file.
- **SC-004**: Invalid command-line arguments are rejected before any conversion begins; the user
  receives a clear, actionable error message.
- **SC-005**: Specifying a combination of arguments that is invalid for the chosen format (e.g.,
  `--bitrate` with `--format flac`) produces an error before conversion begins and no output
  files are created.
- **SC-006**: The tool correctly handles folder trees of arbitrary depth; no WMA file reachable
  from the specified root is missed.
- **SC-007**: When the required audio encoding component is absent, the tool exits immediately
  with a clear error message and exit code `2` before any file operations are performed.
- **SC-008**: In `--dry-run` mode, running the tool against a folder containing WMA files leaves
  no new files on disk; the console output lists every WMA file with its predicted outcome and
  the summary matches the actual folder state.

## Clarifications

### Session 2026-05-31

- Q: How should the tool respond if the required audio encoding component is not installed? → A: Detect at startup — check for the encoder before scanning any files; if missing, report a clear error and exit with code `2` immediately.
- Q: How should per-file progress be communicated during a batch run? → A: Per-file result after each file completes — output a single-line result showing converted, skipped, or failed with a brief reason.
- Q: Should exit codes distinguish batch partial failures from startup/argument errors? → A: Three exit codes — `0` all succeeded or skipped, `1` at least one file-level failure, `2` fatal startup or argument error before any conversion began.
- Q: Should the tool support parallel/concurrent conversion of multiple files? → A: Automatic parallelism — convert files concurrently using available CPU cores; degree of parallelism managed automatically without user configuration.
- Q: Should the tool support a `--dry-run` mode that scans and reports without converting? → A: In scope — a `--dry-run` flag causes the tool to scan, report predicted outcomes, and exit without modifying any files.

## Assumptions

- WMA files are located in an accessible directory on the local file system; network share paths
  are not in scope.
- The tool runs on Windows; paths use Windows conventions. Cross-platform support is not required.
- Embedded album art is treated as a tag field and copied to the output file where the output
  format supports embedded images.
- The default MP3 bitrate when `--bitrate` is not specified is 192 kbps (a widely accepted
  quality default).
- FLAC compression level is fixed at the standard default; no user-configurable compression
  level is required.
- The tool does not delete or move source WMA files; it is read-only with respect to source
  files.
- Concurrent batch conversion (parallelism) is desirable for performance but its degree of
  parallelism is not a specification requirement.
- The application depends on a host-installed audio encoding component to perform the actual
  audio transcoding; installation of that component is outside the application's scope. The tool
  checks for the component's presence at startup and exits with code `2` if it is absent.
- Concurrent conversion is safe because each conversion reads from a distinct source file and
  writes to a distinct output file; no shared mutable state is required between conversions.
