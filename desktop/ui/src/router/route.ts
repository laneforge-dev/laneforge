import type { RevisionKind } from "../api/types/radar";

export type LaneTab = "chat" | "diff";

export const mainLaneId = "main";

export type RepositoryTab = "lanes" | "tasks" | "overlap" | "usage" | "settings";

export type RemovedTasksKind = "archive" | "trash";

export type OverlapPage = "overview" | "conflicts" | "shared" | "files" | "unchecked";

const overlapPages: readonly OverlapPage[] = ["overview", "conflicts", "shared", "files", "unchecked"];

export type SettingsPage = "general" | "repositories" | "agent-defaults" | "agents" | "tools" | "appearance";

const settingsPages: readonly SettingsPage[] = ["general", "repositories", "agent-defaults", "agents", "tools", "appearance"];

function settingsSubPage(value: string | undefined): Exclude<SettingsPage, "general"> | undefined {
  return settingsPages.find((page): page is Exclude<SettingsPage, "general"> => page !== "general" && page === value);
}

export type HomeFilter = "needs-you";

export type Route =
  | { name: "home"; filter?: HomeFilter }
  | { name: "tasks"; removed?: RemovedTasksKind }
  | { name: "task"; taskId: string }
  | { name: "session"; id: string; event?: number }
  | { name: "repositories"; repositoryId: string | null; tab?: Exclude<RepositoryTab, "lanes">; overlap?: Exclude<OverlapPage, "overview"> }
  | { name: "lane"; repositoryId: string; laneId: string; view: LaneTab; path: string | null; run?: string; event?: number }
  | { name: "revision"; repositoryId: string; laneId: string; kind: RevisionKind; sha: string; path: string | null }
  | { name: "settings"; page?: Exclude<SettingsPage, "general"> };

export type RepositoriesRoute = Extract<Route, { name: "repositories" | "lane" | "revision" | "session" }>;
type LaneRoute = Extract<Route, { name: "lane" }>;

const needsYouHome: Route = { name: "home", filter: "needs-you" };
const allRepositories: Route = { name: "repositories", repositoryId: null };

function isRepositorySubTab(value: string | undefined): value is Exclude<RepositoryTab, "lanes"> {
  return value === "tasks" || value === "overlap" || value === "usage" || value === "settings";
}

function overlapSubPage(value: string | null): Exclude<OverlapPage, "overview"> | undefined {
  return overlapPages.find((page): page is Exclude<OverlapPage, "overview"> => page !== "overview" && page === value);
}

function isRemovedTasksKind(value: string | undefined): value is RemovedTasksKind {
  return value === "archive" || value === "trash";
}

function tasksRoute(segment: string | undefined): Route {
  if (!segment) {
    return { name: "tasks" };
  }

  return isRemovedTasksKind(segment) ? { name: "tasks", removed: segment } : { name: "task", taskId: segment };
}

function isRevisionKind(value: string | undefined): value is RevisionKind {
  return value === "commit" || value === "stash";
}

function positiveInteger(value: string | null): number | undefined {
  const number = value === null ? Number.NaN : Number(value);
  return Number.isInteger(number) && number > 0 ? number : undefined;
}

export function laneRoute(repositoryId: string, laneId: string, view: LaneTab = "chat", path: string | null = null): LaneRoute {
  return { name: "lane", repositoryId, laneId, view, path };
}

export function safeDecode(segment: string): string {
  try {
    return decodeURIComponent(segment);
  } catch {
    return segment;
  }
}

function decodeAll(segments: string[]): string[] | null {
  try {
    return segments.map((segment) => decodeURIComponent(segment));
  } catch {
    return null;
  }
}

export function parseRoute(hash: string): Route {
  const [path, query = ""] = hash.replace(/^#/, "").split("?");
  const parts = decodeAll(path.split("/").filter(Boolean));
  if (!parts) {
    return { name: "home" };
  }

  const params = new URLSearchParams(query);
  switch (parts[0]) {
    case "home":
      return params.get("filter") === "needs-you" ? needsYouHome : { name: "home" };
    case "needs-you":
      return needsYouHome;
    case "tasks":
      return tasksRoute(parts[1]);
    case "sessions":
    case "agent":
      return parts[1] ? sessionRoute(parts[1], params) : allRepositories;
    case "agents":
      return allRepositories;
    case "repositories":
      return repositoriesRoute(parts.slice(1), params);
    case "radar":
      return { name: "repositories", repositoryId: parts[1] ?? null };
    case "diff":
      return parts[1] && parts[2] ? laneRoute(parts[1], parts[2], "diff", params.get("path")) : allRepositories;
    case "commit":
    case "stash":
      return parts[1] && parts[2] && parts[3]
        ? { name: "revision", repositoryId: parts[1], laneId: parts[2], kind: parts[0], sha: parts[3], path: params.get("path") }
        : allRepositories;
    case "cockpit":
    case "usage":
    case "costs":
    case "optimization":
    case "limits":
      return { name: "home" };
    case "settings": {
      const page = settingsSubPage(parts[1]);
      return page === undefined ? { name: "settings" } : { name: "settings", page };
    }
    default:
      return { name: "home" };
  }
}

function sessionRoute(id: string, params: URLSearchParams): Route {
  const event = positiveInteger(params.get("event"));
  return { name: "session", id, ...(event === undefined ? {} : { event }) };
}

function repositoriesRoute([repositoryId, lanes, laneId, kind, sha]: string[], params: URLSearchParams): Route {
  if (!repositoryId) {
    return allRepositories;
  }

  if (isRepositorySubTab(lanes)) {
    const overlap = lanes === "overlap" ? overlapSubPage(params.get("overlap")) : undefined;
    return { name: "repositories", repositoryId, tab: lanes, ...(overlap === undefined ? {} : { overlap }) };
  }

  if (lanes !== "lanes" || !laneId) {
    return { name: "repositories", repositoryId };
  }

  const path = params.get("path");
  if (isRevisionKind(kind) && sha) {
    return { name: "revision", repositoryId, laneId, kind, sha, path };
  }

  const event = positiveInteger(params.get("event"));
  const run = params.get("run") || undefined;
  const view: LaneTab = params.get("view") === "diff" || path !== null ? "diff" : "chat";
  return { ...laneRoute(repositoryId, laneId, view, path), ...(run === undefined ? {} : { run }), ...(event === undefined ? {} : { event }) };
}

function query(values: Record<string, string | number | null | undefined>): string {
  const entries = Object.entries(values).filter((entry): entry is [string, string | number] => entry[1] !== null && entry[1] !== undefined);
  return entries.length === 0 ? "" : `?${entries.map(([key, value]) => `${key}=${encodeURIComponent(value)}`).join("&")}`;
}

function lanePath(repositoryId: string, laneId: string): string {
  return `#/repositories/${encodeURIComponent(repositoryId)}/lanes/${encodeURIComponent(laneId)}`;
}

export function formatRoute(route: Route): string {
  switch (route.name) {
    case "home":
      return `#/home${query({ filter: route.filter })}`;
    case "tasks":
      return route.removed ? `#/tasks/${route.removed}` : "#/tasks";
    case "task":
      return `#/tasks/${encodeURIComponent(route.taskId)}`;
    case "session":
      return `#/sessions/${encodeURIComponent(route.id)}${query({ event: route.event })}`;
    case "repositories":
      return route.repositoryId
        ? `#/repositories/${encodeURIComponent(route.repositoryId)}${route.tab ? `/${route.tab}` : ""}${query({ overlap: route.tab === "overlap" ? route.overlap : null })}`
        : "#/repositories";
    case "lane":
      return `${lanePath(route.repositoryId, route.laneId)}${query({
        view: route.view === "diff" ? "diff" : null,
        path: route.view === "diff" ? route.path : null,
        run: route.view === "chat" ? route.run : null,
        event: route.view === "chat" ? route.event : null
      })}`;
    case "revision":
      return `${lanePath(route.repositoryId, route.laneId)}/${route.kind}/${encodeURIComponent(route.sha)}${query({ path: route.path })}`;
    case "settings":
      return route.page ? `#/settings/${route.page}` : "#/settings";
  }
}

const limitsLinks: ReadonlySet<string> = new Set(["usage", "costs", "optimization", "limits"]);

export function isLimitsLink(hash: string): boolean {
  const [first] = hash.replace(/^#/, "").split(/[/?]/).filter(Boolean);
  return first !== undefined && limitsLinks.has(first);
}

export function redirectTarget(hash: string): Route | null {
  const route = parseRoute(hash);
  const canonical = formatRoute(route);
  if (canonical === hash || formatRoute(parseRoute(canonical)) !== canonical) {
    return null;
  }

  return route;
}

export function isRepositoriesRoute(route: Route): route is RepositoriesRoute {
  return route.name === "repositories" || route.name === "lane" || route.name === "revision" || route.name === "session";
}
