# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Rules

- Never put API keys or other secrets in code or `appsettings*.json`. Use `dotnet user-secrets` for local development.
- Work is done only when `dotnet build` and `dotnet test` both pass.
- The product must never invent experience that is not in the resume. Every match-report claim about the candidate (skills, strengths, recommendations) must be grounded in the resume text. Keep this in mind when changing `MatchPrompt` or the analyzer.

## Project

AI job-search copilot built on the Claude API. v1 scope: a resume-vs-job-description match report, with evals. Targets **.NET 10** (`global.json` pins SDK 10.0.400; `Directory.Build.props` sets `net10.0`).

## Commands

The solution file is `job-autopilot.slnx`. `global.json` selects the **Microsoft.Testing.Platform** runner, so `dotnet test` uses MTP syntax (xUnit v3). Test projects are executables.

- Build: `dotnet build`
- Run the API: `dotnet run --project src/JobAutopilot.Api` (OpenAPI + Scalar UI are mapped only in Development)
- Run all tests: `dotnet test`
- Run one test project: `dotnet test --project tests/JobAutopilot.Domain.Tests`
- Run a single test: `dotnet test --project tests/JobAutopilot.Api.Tests -- --filter-method "*Health_returns_ok"` (also `--filter-class`, `--filter-namespace`)

Build settings (in `Directory.Build.props`): `TreatWarningsAsErrors`, nullable enabled. A warning fails the build. NuGet versions are managed centrally in `Directory.Packages.props`. Add versions there and leave `Version` off `PackageReference`.

## Architecture

Clean Architecture with four projects. Dependencies point inward: Api → Infrastructure → Application → Domain.

- **Domain**: entities (`Resume`, `JobDescription`, `MatchReport`) and the `MatchScore` value object. Entities have private constructors and a static `Create(...)` factory that validates through `Guard` and throws `DomainException`. Collections are private `List<T>` fields exposed as `IReadOnlyList<T>`. Timestamps are passed in, never read from the clock.
- **Domain/Skills**: deterministic skill matching. `SkillNormalizer` maps spellings to a canonical key ("C#" → `csharp`, ".NET Core" → `dotnet`, aliases in a `FrozenDictionary`). `SkillComparer` (`IEqualityComparer<string>`) and the `Skill` record compare by that key. `ResumeSkillIndex` holds every listed skill and 1–4 word phrase of the resume text as keys. `SkillMatcher.Reconcile` is how `MatchService` enforces the grounding rule: analyzer-claimed matches the resume cannot back up are dropped, deterministic matches the analyzer missed are added, and a backed-up skill is never reported missing.
- **Application**: services (`ResumeService`, `JobDescriptionService`, `MatchService`), DTOs and FluentValidation validators in `Contracts/`, and ports in `Abstractions/` (repositories, `IUnitOfWork`, `IClock`, `IMatchAnalyzer`). Services return `Result<T>` (`Common/Result.cs`). They do not throw for expected failures. `Error` has an `ErrorKind` (Validation / NotFound / AnalyzerFailure), and implicit conversions let a method `return` either a value or an `Error`. Reusable errors live in `Common/Errors.cs`. Registered through `AddApplication()`.
- **Infrastructure**: EF Core on SQLite (`AppDbContext` also implements `IUnitOfWork`; entity configs in `Persistence/Configurations.cs`). A global convention stores `DateTimeOffset` as UTC ticks so SQLite can sort by it. `ClaudeMatchAnalyzer` implements `IMatchAnalyzer` with the official `Anthropic` C# SDK. Registered through `AddInfrastructure(configuration)`.
- **Api**: minimal API in `Program.cs`. Right now it only exposes `/health`. `public partial class Program;` exists for `WebApplicationFactory`.

### Claude integration (`Infrastructure/Ai`)
- Calls the **beta** Messages endpoint (`client.Beta.Messages.Create`) so it can use the server-side refusal fallback (`server-side-fallback-2026-07-01`, toggled by `Claude:EnableRefusalFallback`).
- Uses structured outputs (`BetaJsonOutputFormat` with `MatchPrompt.Schema()`) and caches the system prompt (`CacheControl` ephemeral). The prompt and schema live in `MatchPrompt.cs`.
- API failures, refusals, `max_tokens` truncation and unparseable JSON all map to `Error.AnalyzerFailure` codes (`analyzer.*`). They are not thrown. `MatchService` also maps `DomainException`s from bad analyzer output, such as an out-of-range score, to `analyzer.invalid_output`.
- `ClaudeOptions` binds the `Claude` config section (Model, MaxTokens, Effort, EnableRefusalFallback, ApiKey). If `Claude:ApiKey` is set, `AnthropicClient` uses it. Otherwise the client is built with no arguments and resolves `ANTHROPIC_API_KEY` or the `ant auth login` profile. Set the key locally with `dotnet user-secrets set "Claude:ApiKey" "<key>" --project src/JobAutopilot.Api` (the Api project has a `UserSecretsId`; secrets load only in Development), or with the `Claude__ApiKey` environment variable. Never put it in `appsettings*.json`. The client is created lazily, so the app and the tests start without credentials. Tests should replace `IMatchAnalyzer` rather than call the real API.

### Persistence notes
- Connection string `ConnectionStrings:Default`, which defaults to `Data Source=jobautopilot.db`.
- There are no EF migrations yet, and nothing creates the schema at startup.

## Tests

xUnit v3 with Shouldly for assertions and NSubstitute for mocks. Use `TestContext.Current.CancellationToken` in async tests.
- `Domain.Tests` and `Application.Tests` contain NetArchTest rules that enforce the layer boundaries. Do not add references that break them.
- `Api.Tests` uses `WebApplicationFactory<Program>`.
