import type { RevisionKind } from "../api/types/radar";

export type Route =
  | { name: "cockpit" }
  | { name: "needs-you" }
  | { name: "agents" }
  | { name: "agent"; id: string; event?: number }
  | { name: "radar"; repositoryId: string | null }
  | { name: "diff"; repositoryId: string; laneId: string; path: string | null }
  | { name: "revision"; repositoryId: string; laneId: string; kind: RevisionKind; sha: string; path: string | null }
  | { name: "costs" }
  | { name: "optimization" }
  | { name: "limits" }
  | { name: "settings" };

export function parseRoute(hash: string): Route {
  const [path, query = ""] = hash.replace(/^#/, "").split("?");
  const parts = path.split("/").filter(Boolean).map(decodeURIComponent);
  const params = new URLSearchParams(query);
  switch (parts[0]) {
    case "needs-you":
      return { name: "needs-you" };
    case "agents":
      return { name: "agents" };
    case "agent":
      return parts[1] ? agentRoute(parts[1], params.get("event")) : { name: "agents" };
    case "radar":
      return { name: "radar", repositoryId: parts[1] ?? null };
    case "diff":
      return parts[1] && parts[2]
        ? { name: "diff", repositoryId: parts[1], laneId: parts[2], path: params.get("path") }
        : { name: "agents" };
    case "commit":
    case "stash":
      return parts[1] && parts[2] && parts[3]
        ? { name: "revision", repositoryId: parts[1], laneId: parts[2], kind: parts[0], sha: parts[3], path: params.get("path") }
        : { name: "agents" };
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

function agentRoute(id: string, event: string | null): Route {
  const sequence = event === null ? Number.NaN : Number(event);
  return Number.isInteger(sequence) && sequence > 0 ? { name: "agent", id, event: sequence } : { name: "agent", id };
}

export function formatRoute(route: Route): string {
  switch (route.name) {
    case "needs-you":
      return "#/needs-you";
    case "cockpit":
      return "#/cockpit";
    case "agents":
      return "#/agents";
    case "agent":
      return `#/agent/${encodeURIComponent(route.id)}${route.event === undefined ? "" : `?event=${route.event}`}`;
    case "radar":
      return route.repositoryId ? `#/radar/${encodeURIComponent(route.repositoryId)}` : "#/radar";
    case "diff":
      return `#/diff/${encodeURIComponent(route.repositoryId)}/${encodeURIComponent(route.laneId)}${
        route.path ? `?path=${encodeURIComponent(route.path)}` : ""
      }`;
    case "revision":
      return `#/${route.kind}/${encodeURIComponent(route.repositoryId)}/${encodeURIComponent(route.laneId)}/${encodeURIComponent(route.sha)}${
        route.path ? `?path=${encodeURIComponent(route.path)}` : ""
      }`;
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
