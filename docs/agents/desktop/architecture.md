# UI architecture

## Purpose

`desktop/ui` is a React app in strict TypeScript, built with Vite. It shows the state of the local host and sends commands to it. It holds no business logic that the host could own.

[Today](#today) describes the code as it is. [Target](#target) is the structure new code follows.

## Today

### Folders in `ui/src`

| Folder | Holds |
|---|---|
| `app` | Start, page selection, dialogs, commands and shortcuts, registration of features |
| `features` | One folder per screen: `home`, `tasks`, `repositories`, `agent` (chat), `diff`, `settings` |
| `domain` | State and rules per topic, such as `lanes`, `tasks`, `pendingInputs`, `radar`, used by several features |
| `state` | Store mechanism, core stores, loading, server events |
| `components` | Shared components. `ui/` holds the primitives, `shell/` the frame of the app |
| `api` | Host client, event stream, contract types |
| `router` | Routes and history |
| `i18n` | [Texts and formats](i18n.md) |
| `lib` | Helpers without domain knowledge |
| `design`, `styles` | [Tokens and motion](ui-design.md) |
| `test` | Fake host and fixtures |

### Import rules

`eslint/importBoundaries.js` enforces:

- A feature never imports another feature. Move shared code to `domain/` or `components/`, or pass it in from `app/`.
- `state`, `domain` and `components` never import a feature. The feature registers a handler instead.

### State

- Shared state is a small store from `state/createStore.ts`. Read it with `useStore`, or with `useStoreSelector` for a slice, so a component renders only when its slice changes. A selector must return a stable value, not a new object each time.
- Core stores are in `state/stores.ts`, topic stores in `domain/<topic>/`.
- Sessions carry a revision. `storeAgent` ignores an older one, because a response can arrive after a newer event.
- `requireClient()` returns the API client. The host connection must exist, which `HostGate` ensures.

### Host connection

- Port and token come from the [shell](shell.md), in the browser from `VITE_HOST_PORT` and `VITE_HOST_TOKEN`.
- Requests go only through `ApiClient`. It sends the bearer token.
- Events use `fetch` with a stream, because `EventSource` cannot send an authorization header.
- The types in `api/types/` are written by hand. Keep them equal to `Laneforge.Contracts`.

### Server events

```mermaid
graph LR
  Host -->|SSE| Dispatcher[handleServerEvent]
  Dispatcher -->|one handler per type| Handlers[app/serverEvents/handlers]
  Handlers -->|agent.event| Batch[eventBatcher, 50 ms] --> Stores
  Handlers -->|other types| Stores
  Stores --> Components
```

- Every event type has exactly one handler in `app/serverEvents/handlers/`, listed in `serverEventHandlers.ts`. A duplicate throws at start, and a test fails when a type has no handler.
- A failing handler does not stop the others. Build handlers with a payload through `payloadHandler`.
- A topic registers its reloads in its `events.ts`, which `app/registerFeatures.ts` calls once at start.
- Agent output is collected for 50 ms and applied in one update. Any other event flushes it first, so the order stays correct.
- After `resync`, or a `ready` that did not resume, the UI has missed events. Data that is changed by events must register a reload with `registerSnapshotRefresh` or `registerResync`.
- A topic that needs data at start registers `registerInitialLoad`.

### Composer and drafts

- Every place that sends a message uses `useComposer` from `components/composer/` with its own `ComposerTarget`. It handles sending, attachments, blocking and putting unsent text back.
- Drafts are text only and live in local storage, one per session, lane or pending input (`domain/drafts/drafts.ts`). Sending clears the draft; removing its owner must remove it too.

### Routing

- Routes are hash routes typed in `router/route.ts`. Change the route with `navigate` and `replaceRoute`, never by assigning `window.location.hash`.
- `parseRoute` and `formatRoute` must round-trip. Old links are redirected there; keep them working.
- The last route is restored at start.

### Commands and shortcuts

`app/appCommands.ts` defines the shortcuts of all commands, and `app/menuCommands.ts` runs them. On macOS the native menu handles the commands in `nativeMenuCommands`; the web handler skips them there, else they would run twice. A new shortcut that belongs into the native menu also needs an entry in [`menu.rs`](shell.md#menu).

A command that belongs to a view, such as stopping the agent, is sent as the window event `laneforge:menu` and handled in that view.

## Target

New features and modules follow the target. Existing code keeps its pattern when you change it; do not restructure it on the side.

- Imports go one way: `app` → `features` → `domain` → `core`.
- A feature has `components/`, `hooks/` and a public `index.ts`. Other code imports only from that index.
- These building blocks do not exist yet. Only their own issue may introduce them, else two variants appear: `createServices` and TanStack Query, generated API types (both [issue 8](https://github.com/laneforge-dev/laneforge/issues/8)), the folders `core/` and `shared/`. Until then use what is described under Today.

## Rules

- Function components with hooks. One exported component per file; small private helper components are allowed. The primitives in `components/ui/` may export several parts. Some older files export more; do not follow them.
- Use the shared primitives instead of raw `button`, `input`, `select` and `textarea`. Lint enforces it.
- Load heavy parts lazily, like the main pages in `app/mainPages.ts` and the diff editor.
- Name the library in the plan before adding one, and check first whether an installed one covers the need.

## Adding a feature

1. Create `features/<name>/` with `components/`, `hooks/` and `index.ts`.
2. Put state and rules that another feature could need into `domain/<topic>/`.
3. Add the route in `router/route.ts`, the lazy page in `app/mainPages.ts` and the case in `app/App.tsx`. A new main page also needs its entry in `components/shell/AppRail.tsx`, `router/routeTransition.ts` and the views of `e2e/headerActions.spec.ts`.
4. Add event handlers in `app/serverEvents/handlers/` and `serverEventHandlers.ts`. Register reloads in `events.ts` and `app/registerFeatures.ts`.
5. Add navigation in `components/shell/AppRail.tsx` and a command in `app/appCommands.ts` if users reach it directly.
6. Put texts into `i18n/messages.en.json` and add the folder to `eslint.migrated.js`.
7. Also affected: a page object and actions in `e2e-real/`, the list of views in `e2e/headerActions.spec.ts`, stories for new shared components, `docs/features.md`, screenshots.
