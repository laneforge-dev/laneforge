import type { RevisionKind } from "../api/types/radar";

export type LaneTab = "chat" | "diff";

export const mainLaneId = "main";

export type Route =
  | { name: "cockpit" }
  | { name: "needs-you" }
  | { name: "session"; id: string; event?: number }
  | { name: "repositories"; repositoryId: string | null }
  | { name: "lane"; repositoryId: string; laneId: string; view: LaneTab; path: string | null; run?: string; event?: number }
  | { name: "revision"; repositoryId: string; laneId: string; kind: RevisionKind; sha: string; path: string | null }
  | { name: "costs" }
  | { name: "optimization" }
  | { name: "limits" }
  | { name: "settings" };

export type RepositoriesRoute = Extract<Route, { name: "repositories" | "lane" | "revision" | "session" }>;
export type LaneRoute = Extract<Route, { name: "lane" }>;

const allRepositories: Route = { name: "repositories", repositoryId: null };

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

export function parseRoute(hash: string): Route {
  const [path, query = ""] = hash.replace(/^#/, "").split("?");
  const parts = path.split("/").filter(Boolean).map(decodeURIComponent);
  const params = new URLSearchParams(query);
  switch (parts[0]) {
    case "needs-you":
      return { name: "needs-you" };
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
    case "costs":
      return { name: "costs" };
    case "optimization":
      return { name: "optimization" };
    case "limits":
      return { name: "limits" };
    case "settings":
      return { name: "settings" };
    default:
      return { name: "cockpit" };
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
    case "needs-you":
      return "#/needs-you";
    case "cockpit":
      return "#/cockpit";
    case "session":
      return `#/sessions/${encodeURIComponent(route.id)}${query({ event: route.event })}`;
    case "repositories":
      return route.repositoryId ? `#/repositories/${encodeURIComponent(route.repositoryId)}` : "#/repositories";
    case "lane":
      return `${lanePath(route.repositoryId, route.laneId)}${query({
        view: route.view === "diff" ? "diff" : null,
        path: route.view === "diff" ? route.path : null,
        run: route.view === "chat" ? route.run : null,
        event: route.view === "chat" ? route.event : null
      })}`;
    case "revision":
      return `${lanePath(route.repositoryId, route.laneId)}/${route.kind}/${encodeURIComponent(route.sha)}${query({ path: route.path })}`;
    case "costs":
      return "#/costs";
    case "optimization":
      return "#/optimization";
    case "limits":
      return "#/limits";
    case "settings":
      return "#/settings";
  }
}

export function isRepositoriesRoute(route: Route): route is RepositoriesRoute {
  return route.name === "repositories" || route.name === "lane" || route.name === "revision" || route.name === "session";
}
