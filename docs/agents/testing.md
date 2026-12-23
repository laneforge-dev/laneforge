# Testing

## Required tests

| Change | Tests |
|---|---|
| Logic | Unit or integration test |
| UI flow | Also a mocked E2E test |
| Interplay of host and UI | Also a real E2E test |
| Bug | First a test that fails because of the bug, then the fix |

Test through the interface callers use, not through internals. See [end-to-end tests](e2e.md) for both browser suites.

## Backend

xUnit v3 on Microsoft.Testing.Platform with AwesomeAssertions. Run one project with `rtk bypass dotnet test --project backend/tests/<Project>`. Git tests need Git 2.38 or newer on `PATH`.

| Project | Covers |
|---|---|
| `Laneforge.Common.UnitTests` | Shared building blocks |
| `Laneforge.Git.IntegrationTests` | Git module against real repositories |
| `Laneforge.Agents.UnitTests`, `Laneforge.Agents.IntegrationTests` | Parsers and hooks; sessions against fake agent processes |
| `Laneforge.App.UnitTests`, `Laneforge.App.IntegrationTests` | Use cases, persistence, jobs |
| `Laneforge.Server.IntegrationTests` | Routes, security, event stream |
| `Laneforge.Cli.IntegrationTests` | Commands, run in process |
| `Laneforge.SourceGenerators.UnitTests` | Generated code, as Verify snapshots |
| `Laneforge.CommandLine.UnitTests`, `Laneforge.Migrations.IntegrationTests`, `Laneforge.BenchmarkReport.*Tests` | Tools |
| `Laneforge.Testing` | Shared harnesses, fakes and fixtures; no tests |
| `Laneforge.FakeAgents` | Executable that plays an agent CLI |
| `Laneforge.Benchmarks` | [Benchmarks](benchmarks.md) |

Rules:

- Put helpers used by more than one project into `Laneforge.Testing`, and agent protocol fixtures into its `Fixtures/`.
- Use real Git, real SQLite and real processes. Fake only external boundaries such as `IGit`, `IGitHub` and `IAgent`, with the existing fakes in `Laneforge.Testing` instead of a mocking library, so tests keep the behavior of the real module.
- Never touch the real home folder. Replace `IUserEnvironment` with `TestUserEnvironment` and time with `FakeTimeProvider`.
- Guard pooled buffers with `CountingBufferPool`.

Entry points:

| To test | Use |
|---|---|
| An App use case | `AppHarness` with `FakeGit`, `FakeGitHub` and `FakeAgent`. `FakeGit` applies the same transaction rule as the real module |
| A session | `SessionWorld` with `FakeAgent.Exclusive()` or `FakeAgent.Shared()`; script output with `FakeAgentScript`, hooks with `FakeAgentHooks`, timeouts with `AdvanceUntilDoneAsync` |
| A route | `ServerHarness` |
| A CLI command | `CliHarness`. Only `ClaudeTerminalTests` start the real process, because they need a console |
| A tool in `backend/tools/` | `ToolHarness` |
| The Codex daemon protocol | `FakeCodexDaemon`, a real socket and WebSocket in process |

Some tests guard a rule for the whole code base. When one fails, fix the code it names instead of the test:

- `ErrorValuesTests`: every variable part of an exception message is in its `Values`.
- `TextCodesTests`: Contracts mirrors every text code.
- `desktop/ui/src/i18n/backendCodes.test.ts`: every backend code has a text in `locales/en/`.

## UI

Vitest has two projects. `rtk pnpm test` runs both; add `--project unit` or `--project storybook` for one, and a path for one file.

- **`unit`:** Testing Library in jsdom. Tests sit next to the code as `<Name>.test.ts(x)`. `src/test/fakeHost.ts` answers host requests and `src/test/fixtures.ts` builds contract objects; use them instead of new mocks.
- **`storybook`:** renders every story in Chromium and fails on accessibility violations.

A new shared component needs a story. Stories sit in a `stories/` folder next to the component; their title places them in the sidebar order of `.storybook/main.ts`. Run Storybook with `rtk pnpm storybook` on port 6006.

## Rust shell

Tests are `#[cfg(test)]` modules in the file they test. Run them with `cargo test`.

## CI

The jobs, their paths and their systems are defined in `.github/workflows/ci.yml`. `ci` is the required check on `main`; it accepts skipped jobs.

| Job | On a pull request | Runs when a pull request changes |
|---|---|---|
| `backend` | Windows | Backend, plugins, `locales/` |
| `ui` | Ubuntu | UI source, mocked E2E, UI configuration, `locales/`, and the files UI tests read: backend code classes and `desktop/shell/src/menu.rs` |
| `e2e-real` | Windows | Backend source, plugins, the real suite, and the UI code that talks to the host: `src/api`, `src/state`, `src/app/serverEvents` |
| `desktop` | Windows | `desktop/shell/` |

- A workflow change runs every job on its pull request system. A push to `main` runs every job on Windows and macOS, unless it changed only docs.
- The label `ci:full` runs that full matrix on a pull request. Set it when a change to processes, paths, Git or the shell was not checked on a Mac. Adding any label restarts CI.
- When a test starts to read files outside its own area, add them to the filter of its job.
- GitHub cancels macOS jobs that get no runner. Rerun them with `gh run rerun <run> --failed`; an untested system does not count as green.
