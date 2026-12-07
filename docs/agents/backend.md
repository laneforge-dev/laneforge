# Backend Architecture and C# Conventions

## Architecture

- `src/Laneforge.Core`: Git, Radar, Agents, pricing, lanes and SQLite stores.
- `src/Laneforge.Contracts`: API routes and response records mirrored by UI TypeScript types.
- `src/Laneforge.SourceGenerators`: AOT-safe service, endpoint and options registration.
- `src/Laneforge.Host`: .NET 10 Native AOT sidecar exposing a token-protected local HTTP and SSE API.
- `src/Laneforge.Cli`: Native AOT `laneforge-cli` command-line tool built on ConsoleAppFramework, using Core and Contracts directly.
- `tests/`: unit, source-generator and host integration tests using real temporary Git repositories.
- Central package versions live in `Directory.Packages.props`.
- Managed worktrees live under `~/.laneforge/worktrees`; local state lives in `~/.laneforge/laneforge.db`. `scripts/dev.sh` and `scripts/dev.ps1` use a throwaway database in its temp folder instead, so development data is wiped on every run.

## Existing implementations

- Before planning a ported feature, inspect the paused prototype in `../../server/backend` and state intentional deviations.
- `Laneforge.Host` follows applicable patterns in `~/Desktop/Programming/Chatly/src/Chatly.WebApi`, subject to the AOT constraints below.

## C# conventions

- One top-level type per file; nested types are allowed.
- Each project has one root `Abstraction/` directory. Group interfaces by feature and match namespaces to folders.
- Host use cases use Mediator with Query/Command, Handler, Validator and Endpoint under `Features/<Feature>/Endpoints/<UseCase>/`.
- Use pipeline behaviours, `IEndpoint` and exceptions with `errorCode`.
- DI uses `Laneforge.SourceGenerators`: service lifetime attributes, `[Option("Section")]` and automatic `IEndpoint` registration. Do not add manual registrations.
- Empty lists are `[]`, never `null`. Prefer collection expressions over `.ToList()`.
- Every options section name is `nameof(T)`.
- API contract changes must update matching UI TypeScript types.

## AOT constraints

- `Laneforge.Host` and `Laneforge.Cli` must publish with Native AOT without trim/AOT warnings.
- Use source-generated `System.Text.Json`; avoid reflection and EF Core.
- Console logs go to stderr because the first stdout line is the sidecar `{"port":n}` handshake.

## Skills

- Test runs: `dotnet-test:run-tests`
- Test authoring: `dotnet-test:code-testing`
- Refactors: `dotnet:csharp-refactoring`
- Build failures: matching `dotnet-msbuild:*` skill
- Radar performance: `dotnet-diag:analyzing-dotnet-performance`

