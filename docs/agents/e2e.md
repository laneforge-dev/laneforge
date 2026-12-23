# End-to-end tests

Run everything here from `desktop/ui`, after `rtk pnpm test:e2e:install` once.

| Suite | Folder | Host | Command |
|---|---|---|---|
| Mocked | `e2e/` | Requests answered by the test | `rtk pnpm test:e2e` |
| Real | `e2e-real/` | Real `Laneforge.Server`, fake agents | `rtk pnpm test:e2e:real` |
| Real agents | `e2e-real/realAgents.spec.ts` | Real server, real `claude` and `codex` | `rtk pnpm test:e2e:real:agents` |

On a pull request, CI runs the mocked suite on Ubuntu and the real suite on Windows, each only for [the paths that affect it](testing.md#ci). The real suite cannot run on Ubuntu, because the host starts only on macOS and Windows.

Use the mocked suite for what the UI does alone: layout, focus, keyboard, tooltips, transitions. Use the real suite when the result depends on the host: Git, sessions, events, stored state.

## Mocked suite

Playwright starts the Vite dev server on port 4173 and points it at host port 4174, where nothing listens. Each spec answers the requests with `page.route`.

`headerActions.spec.ts` enforces the [header action rules](desktop/ui-design.md#header-actions) on the main views listed in it. Add a new main view there.

## Real suite

`globalSetup` builds the server (Debug) and one UI bundle; `LANEFORGE_E2E_SKIP_BUILD=1` skips the server build. `LANEFORGE_E2E_KEEP=1` keeps the sandbox and prints its path.

- Each worker has its own host, UI server and sandbox with its own `HOME`, so `~/.claude` and `~/.codex` stay untouched.
- Before every test the host resets itself through [`POST /api/test/reset`](backend/server.md#test-mode). Tests never depend on each other or on their order.
- There are no retries. Fix a flaky test instead of repeating it.

### Writing a test

- Build state with `seed` (`support/seed.ts`) and `api`, not by clicking. Seeded repositories have a GitHub `origin` that Git rewrites to a local bare repository.
- Act through the page objects in `pages/`. Use role-based locators and web-first assertions only.
- Check side effects in the database with `rows(sandbox)`.
- Take lane ids from the seeded objects or the API. They are Guids; never build them from names.
- Declare what the test covers with `covers("<action id>")`. The ids are in `actions/actions.ts`; add one for every new user action. `rtk pnpm test:e2e:coverage` prints the coverage without starting a host. It only reports; `enforceActionCoverage` in `actions/coverageGate.ts` would make it fail.
- Every spec runs in `light-wide` and `dark-wide`. Specs in `narrowSpecs` (`playwright.real.config.ts`) also run at 800×700. Add a spec there only if it does not need the page sidebar, which the narrow layout collapses.

### Guards

The `guards` fixture fails a test on console errors, page errors and identical GET requests to the host within 250 ms. For an intended case call `guards.allowConsoleError()`, `guards.allowDuplicateRequest()` or `guards.pause()` in that test. `expectAccessible(page)` checks WCAG 2.1 A and AA.

### Fake agents

The fakes are in `e2e-real/fixtures/bin/`; `support/scenarios.ts` builds their prompts and expected replies. The first word of a prompt selects the behavior:

| Prompt | Behavior | Claude | Codex |
|---|---|---|---|
| `EDIT <file> <text>` | Appends to the file and commits | yes | yes |
| `ASK <command>` | Requests approval to run a command | yes | yes |
| `QUESTION <text>` | Asks a question with Option A and Option B | yes | no |
| `LONG` | Streams steps until interrupted or prompted again | yes | no |
| `FAIL` | Ends the turn with an error | yes | no |
| `CRASH` | Exits with code 3 | yes | no |
| `VERIFY` | Runs a test command three times with long output | yes | no |
| anything else | Plain streamed reply | yes | yes |

The fake `gh` answers sign-in and pull request commands and logs each call to `LANEFORGE_E2E_GH_LOG`. When the host starts to use a new CLI command or protocol message, teach it to the fake.

## Real agents

Opt-in only, because each run makes real model turns and costs money. It uses `LANEFORGE_E2E_CLAUDE` and `LANEFORGE_E2E_CODEX`, else the CLIs on `PATH`, with the login you already have. The suite never stores or passes credentials.
