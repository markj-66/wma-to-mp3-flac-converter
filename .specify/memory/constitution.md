<!--
  SYNC IMPACT REPORT
  ==================
  Version change: (new) → 1.0.0
  Added sections:
    - Core Principles: I–V (all new)
    - Error Taxonomy & Propagation Rules (new)
    - Coding Standards & Conventions (new)
    - Governance (new)
  Templates updated:
    - .specify/templates/plan-template.md ✅ (Constitution Check updated)
    - .specify/templates/spec-template.md ✅ (no structural changes required)
    - .specify/templates/tasks-template.md ✅ (no structural changes required)
  Deferred TODOs: none
-->

# WMA-to-MP3 Converter Constitution

## Core Principles

### I. Error Handling First (NON-NEGOTIABLE)

- No `try/catch` blocks anywhere in the codebase except in catastrophic framework-level scenarios
  (e.g., static constructors, truly unrecoverable process failures). Any `try/catch` introduced
  MUST be accompanied by a written justification in a code comment and flagged in PR review.
- All service, application, and infrastructure methods MUST return `ErrorOr<T>` (using the
  `ErrorOr` NuGet library). `void`-returning methods that can fail MUST return `ErrorOr<Success>`.
- All domain and application errors MUST be represented as typed `static readonly Error` fields
  defined in a dedicated `*Errors` class per domain aggregate. No ad-hoc `Error.Failure("...")`
  strings scattered in logic code.
- Infrastructure implementations MUST convert all external failures (file I/O, codec process
  exits, argument errors) into `ErrorOr` error values — they MUST NOT re-throw.
- The Presentation layer MUST map `ErrorOr` failure states to human-readable console error output.
  Raw exception messages, stack traces, or internal error codes MUST NOT be exposed to users.
- Errors MUST flow upward through layers as `ErrorOr<T>` results without re-wrapping. Use
  `.Then()`, `.ThenAsync()`, `.Match()`, and `.MatchFirst()` from the `ErrorOr` API for chaining.

**Error categories**:

| Category           | Usage                                                    |
| ------------------ | -------------------------------------------------------- |
| `Error.Validation` | Bad input, unsupported format, missing required argument |
| `Error.NotFound`   | Source file missing, output directory not found          |
| `Error.Conflict`   | Output file already exists and overwrite not permitted   |
| `Error.Unexpected` | Recoverable unexpected infrastructure failure            |
| `Error.Failure`    | Unrecoverable failure (codec crash, permission denied)   |

**Error naming convention**: `{Domain}Errors.{Entity}.{Condition}`
(e.g., `ConversionErrors.SourceFile.NotFound`, `ConversionErrors.Encoder.Failed`)

### II. Layered Architecture (NON-NEGOTIABLE)

The codebase MUST be organized into four discrete layers with strictly enforced dependency rules:

1. **Domain Layer** — pure logic, immutable models, value objects, domain services.
   No external package dependencies beyond the BCL. No I/O. No static mutable state.
2. **Application Layer** — orchestrates domain logic via use cases. Uses interfaces for all
   external interactions. Returns `ErrorOr<T>` for all operations. Depends only on Domain.
3. **Infrastructure Layer** — implements interfaces defined by Application. Wraps all external
   services (FFmpeg, file system). MUST convert all failures to `ErrorOr` values. Depends on
   Application and Domain.
4. **Presentation Layer (Console)** — responsible only for argument/input parsing, output
   formatting, and mapping `ErrorOr` results and errors to console output. Depends on Application
   and Domain only; MUST NOT reference Infrastructure concrete types directly.

**Forbidden dependencies**:

- Domain MUST NOT reference Application, Infrastructure, or Presentation.
- Application MUST NOT reference Infrastructure or Presentation.
- Infrastructure MUST NOT reference Presentation.
- Presentation MUST NOT contain business logic or domain decisions.
- No layer may bypass this hierarchy via direct instantiation of concrete types from other layers.

All cross-layer communication MUST use interfaces defined in the Application layer.
The composition root (`Program.cs`) is the sole location where concrete implementations
are wired to interfaces.

### III. Test-Driven Development (NON-NEGOTIABLE)

- Minimum **80% line and branch coverage** MUST be maintained at all times, enforced via
  Coverlet + a CI quality gate. A PR that drops coverage below 80% MUST NOT be merged.
- The TDD cycle MUST be followed: write a failing test → implement the minimum code to pass →
  refactor. No production code may be written without a corresponding failing test first.
- Unit tests MUST:
  - Cover all domain logic (models, value objects, domain services).
  - Cover all application use cases.
  - Mock all infrastructure dependencies using test doubles (no real file system, no real FFmpeg).
  - Assert both the success path (`result.IsError == false`) and error path (`result.IsError == true`).
- No integration test may rely on live external services; use in-process stubs or fakes.

**Test folder structure**:

```
tests/
├── WmaToMp3.Domain.Tests/
├── WmaToMp3.Application.Tests/
├── WmaToMp3.Infrastructure.Tests/
└── WmaToMp3.Presentation.Tests/
```

**Test naming convention**: `{MethodUnderTest}_{Scenario}_{ExpectedResult}`
(e.g., `Convert_WhenSourceFileNotFound_ReturnsNotFoundError`)

**Required test types**:

- Unit tests for all layers (mandatory for every public method with logic).
- Infrastructure adapter tests using stubs/fakes (no live processes or file system).

### IV. Immutability & Functional Style (NON-NEGOTIABLE)

- All domain models and value objects MUST be `readonly record struct` or `readonly record` types.
- No mutable public state — all properties MUST be `init`-only or purely computed.
- No `static` mutable fields or properties anywhere in the codebase.
- No `async void` methods. All async methods MUST return `Task`, `Task<T>`, or `ValueTask<T>`.
- No magic strings or magic numbers. All constants MUST be named `const` fields defined in a
  dedicated static `Constants` class or as enum members.
- C# 13 language features (primary constructors, collection expressions, etc.) are permitted
  and encouraged where they improve clarity without sacrificing readability.
- All fields set once MUST be declared `readonly`.

### V. Dependency Injection & Composition Root

- All services MUST be registered through the DI container
  (`Microsoft.Extensions.DependencyInjection`).
- No service may be instantiated directly with `new` outside of tests or the composition root.
- The composition root (`Program.cs`) is the sole location that wires concrete implementations
  to their interfaces.
- Constructor injection MUST be the only injection pattern used. Property injection and method
  injection are forbidden.
- Infrastructure implementations MUST be registered with appropriate lifetimes:
  Transient for stateless per-operation services; Singleton for shared stateless services.

## Error Taxonomy & Propagation Rules

All errors defined in this project MUST be declared as `static readonly Error` fields
within a `*Errors` static class scoped to the relevant domain or application layer.

**Naming pattern**: `{Aggregate}Errors.{Entity}.{Condition}`

Examples:

```csharp
public static class ConversionErrors
{
    public static class SourceFile
    {
        public static readonly Error NotFound =
            Error.NotFound("Conversion.SourceFile.NotFound",
                "The source WMA file could not be found.");

        public static readonly Error FormatUnsupported =
            Error.Validation("Conversion.SourceFile.FormatUnsupported",
                "The source file is not a supported WMA format.");
    }

    public static class OutputFile
    {
        public static readonly Error AlreadyExists =
            Error.Conflict("Conversion.OutputFile.AlreadyExists",
                "An MP3 file already exists at the specified output path.");
    }

    public static class Encoder
    {
        public static readonly Error Failed =
            Error.Failure("Conversion.Encoder.Failed",
                "The audio encoder failed to produce output.");
    }
}
```

**Propagation rules**:

- Errors MUST NOT be re-wrapped as they flow upward through layers.
- Use `.Then()` / `.ThenAsync()` to chain successful continuations.
- Use `.MatchFirst()` at the Presentation layer boundary to map errors to console messages.
- The Presentation layer MUST display concise, user-facing messages for each error category.
  It MUST NOT expose stack traces, raw exception text, or internal error codes.

## Coding Standards & Conventions

### Naming Conventions

| Artifact        | Convention                          | Example                    |
| --------------- | ----------------------------------- | -------------------------- |
| Interfaces      | `I` prefix + PascalCase             | `IAudioConverter`          |
| Implementations | PascalCase (no special suffix)      | `FfmpegAudioConverter`     |
| Error classes   | PascalCase + `Errors` suffix        | `ConversionErrors`         |
| Value objects   | PascalCase `readonly record struct` | `FilePath`, `AudioFormat`  |
| Use cases       | PascalCase + `UseCase` suffix       | `ConvertAudioUseCase`      |
| Test classes    | Mirrors production class + `Tests`  | `ConvertAudioUseCaseTests` |
| Constants class | `static class` + PascalCase         | `ConversionConstants`      |

### File & Folder Layout

```
src/
├── WmaToMp3.Domain/
│   ├── Models/              # Immutable domain models & value objects
│   ├── Services/            # Pure domain services (no I/O)
│   └── Errors/              # Typed error definitions
├── WmaToMp3.Application/
│   ├── UseCases/            # One file per use case
│   ├── Interfaces/          # Contracts for infrastructure adapters
│   └── Errors/              # Application-level error definitions
├── WmaToMp3.Infrastructure/
│   ├── Audio/               # FFmpeg adapter, codec process wrappers
│   ├── FileSystem/          # File system adapter
│   └── DependencyInjection/ # Infrastructure DI registration extension
└── WmaToMp3.Presentation/
    ├── Commands/            # CLI argument/command handlers
    ├── Output/              # Console output formatters
    └── Program.cs           # Entry point & composition root

tests/
├── WmaToMp3.Domain.Tests/
├── WmaToMp3.Application.Tests/
├── WmaToMp3.Infrastructure.Tests/
└── WmaToMp3.Presentation.Tests/
```

### Required Documentation

- All public interfaces MUST have XML doc comments (`///`) describing purpose and return semantics.
- All public `*Errors` classes and their members MUST include a description of when each error
  occurs and what remediation is expected.
- Inline comments MUST be added only for non-obvious reasoning. Self-explanatory code MUST NOT
  be commented.

## Governance

This constitution supersedes all other practices, patterns, and conventions in this repository.
All pull requests MUST be verified against these principles before merging.

**Amendment Procedure**:

1. Raise an amendment proposal (as a PR description or issue) describing: what changes, why it
   changes, and the migration impact on existing code and templates.
2. The amendment MUST be reviewed and approved before any code implementing the change is merged.
3. The constitution version MUST be bumped per the versioning policy below.
4. All dependent templates (plan, spec, tasks) and runtime docs MUST be updated in the same
   commit as the constitution amendment.

**Versioning Policy**:

- MAJOR: Backward-incompatible governance or principle removals/redefinitions.
- MINOR: New principle or section added, or materially expanded guidance.
- PATCH: Clarifications, wording improvements, typo fixes, non-semantic refinements.

**Compliance Review** — every PR review MUST verify:

- No `try/catch` blocks introduced without justification.
- All new methods that can fail return `ErrorOr<T>`.
- New types respect immutability requirements.
- Test coverage gate has not regressed below 80%.
- Layer dependency boundaries have not been violated.
- No `static` mutable state introduced.
- No `async void` methods introduced.

**Version**: 1.0.0 | **Ratified**: 2026-05-31 | **Last Amended**: 2026-05-31
