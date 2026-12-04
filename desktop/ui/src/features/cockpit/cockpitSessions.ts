import type { AgentEvent, AgentSession } from "../../api/types/agents";
import type { PendingInput } from "../../api/types/pendingInputs";
import type { Repository } from "../../api/types/repositories";
import { groupAgents, noLimits } from "../../components/groupAgents";
import { buildTimeline, type TimelineItem } from "../agent/timeline/buildTimeline";

export interface CockpitGroup {
  key: string;
  name: string;
  sessions: AgentSession[];
  needsYou: number;
}

export type ChatEntry =
  | { kind: "user"; key: string; text: string; at: string }
  | { kind: "agent"; key: string; text: string; at: string }
  | { kind: "tool"; key: string; title: string; detail: string | null; failed: boolean }
  | { kind: "error"; key: string; text: string };

export function isCockpitSession(session: AgentSession, pending: Map<string, PendingInput>): boolean {
  if (session.archivedAt) {
    return false;
  }

  if (pending.has(session.id)) {
    return true;
  }

  if (session.status === "Running" || session.status === "Starting") {
    return true;
  }

  return session.kind === "Managed" && session.status === "Idle";
}

export function cockpitSessions(sessions: AgentSession[], pending: Map<string, PendingInput>): AgentSession[] {
  return sessions
    .filter((session) => isCockpitSession(session, pending))
    .sort(
      (left, right) =>
        Number(pending.has(right.id)) - Number(pending.has(left.id)) || Date.parse(right.updatedAt) - Date.parse(left.updatedAt)
    );
}

export function cockpitGroups(
  sessions: AgentSession[],
  repositories: Repository[],
  pending: Map<string, PendingInput>
): CockpitGroup[] {
  const order = new Map(sessions.map((session, index) => [session.id, index]));
  return groupAgents(sessions, repositories, noLimits)
    .map((group) => ({
      key: group.key,
      name: group.name,
      sessions: [...group.sessions].sort((left, right) => (order.get(left.id) ?? 0) - (order.get(right.id) ?? 0)),
      needsYou: group.sessions.filter((session) => pending.has(session.id)).length
    }))
    .sort((left, right) => (order.get(left.sessions[0].id) ?? 0) - (order.get(right.sessions[0].id) ?? 0));
}

function toolTarget(input: string | null): string | null {
  if (!input) {
    return null;
  }

  try {
    const parsed = JSON.parse(input) as Record<string, unknown>;
    const value = ["command", "file_path", "path", "pattern", "url", "description"]
      .map((key) => parsed[key])
      .find((candidate) => typeof candidate === "string");
    return typeof value === "string" ? value.split("\n")[0] : null;
  } catch {
    return input.split("\n")[0];
  }
}

function entryOf(item: TimelineItem, at: string): ChatEntry | null {
  switch (item.kind) {
    case "prompt":
      return { kind: "user", key: item.key, text: item.text, at };
    case "text":
      return { kind: "agent", key: item.key, text: item.text, at };
    case "tool":
      return { kind: "tool", key: item.key, title: item.name, detail: toolTarget(item.input), failed: item.isError };
    case "files":
      return {
        kind: "tool",
        key: item.key,
        title: `${item.paths.length} ${item.paths.length === 1 ? "file" : "files"} changed`,
        detail: item.paths.slice(0, 3).join(" · "),
        failed: false
      };
    case "error":
      return { kind: "error", key: item.key, text: item.text };
    default:
      return null;
  }
}

export function chatTail(events: AgentEvent[], limit: number): ChatEntry[] {
  const times = new Map(events.map((event) => [String(event.sequence), event.createdAt]));
  return buildTimeline(events)
    .map((item) => entryOf(item, times.get(item.key) ?? ""))
    .filter((entry): entry is ChatEntry => entry !== null)
    .slice(-limit);
}

export function contextPercent(events: AgentEvent[]): number | null {
  for (let index = events.length - 1; index >= 0; index--) {
    const usage = events[index].usage;
    if (usage?.contextTokens && usage.contextWindow) {
      return Math.round((usage.contextTokens / usage.contextWindow) * 100);
    }
  }

  return null;
}
