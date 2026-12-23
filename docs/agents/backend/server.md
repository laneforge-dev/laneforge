# Server

## Purpose

`Laneforge.Server` is the process behind the desktop app. The Tauri shell starts it as the sidecar `laneforge-host`; the UI, the CLI and the plugins talk to it over loopback.

## Security

Every program on the computer can reach a loopback port, so the server trusts nobody by default:

- It listens on a random port on `127.0.0.1` only.
- The `Host` header must be exactly `127.0.0.1:<port>`. This stops DNS rebinding from a web page.
- CORS allows only the origins of the app and the dev server.
- Every request needs a bearer token. The UI token comes from the shell through `LANEFORGE_TOKEN`. The CLI token is random per start and is written to the discovery file. On macOS only the user can read that file; on Windows it has the permissions of the data folder.
- Every endpoint declares `RequireClient`: `Cli` for hooks, the launcher and the task tools of agents, `Ui | Cli` for reads both use, else `Ui`. Startup throws when an endpoint has none.

## Start and stop

1. Handle helper commands of the same executable, such as the guard process.
2. Build the host and register the modules.
3. Open the process ledger and end processes a crash left behind.
4. Run the [app startup](architecture.md#startup).
5. Listen, write the discovery file, then print `{"port":n}` as the first line on stdout. The shell waits for that line, so all logs go to stderr.
6. Stop when stdin closes. The shell holds it open, so the host also ends when the shell crashes.

Agent processes that still run after the shutdown timeout are ended.

## Endpoints

- Route, send the message, return the result. See the [endpoint checklist](architecture.md#extending).
- `LaneforgeExceptionHandler` maps `LaneforgeErrorKind` to a status and writes problem details with `errorCode`, `values`, and for some errors `errors`, `fieldErrors` or `current`. Endpoints never choose an error status. Only the hook route answers an unknown hook kind with 404 itself.
- Paths are constants in `ApiRoutes`.

## Test mode

With `LANEFORGE_TEST_MODE=1` the host maps `POST /api/test/reset`, else the route does not exist. It calls `IAppStateReset`, which pauses the jobs, stops live sessions, deletes all rows except the installation row, and the stored files, clears every resettable state and runs the state loaders again. New in-memory state must be [resettable](architecture.md#background-work).

## Environment variables

| Variable | Meaning |
|---|---|
| `LANEFORGE_TOKEN` | UI token, required |
| `LANEFORGE_DATA_DIR` | Data folder, default `~/.laneforge` |
| `LANEFORGE_HOOK_FILE` | Path of the discovery file, default `hook.json` in the data folder |
| `LANEFORGE_TEST_MODE` | Test mode |

The CLI has [its own](cli.md#hooks).

To run the server alone, set `LANEFORGE_DATA_DIR` to a throwaway folder and `LANEFORGE_TOKEN` to any value, then run `rtk dotnet run --project backend/src/Laneforge.Server`.

## Diagnostics

`GET /api/diagnostics/metrics` (UI token) returns all `Laneforge.*` meters. From outside, for a host started with `dotnet run`: `rtk dotnet-counters monitor -n Laneforge.Server --counters Laneforge.*`. The packaged host has another process name.
