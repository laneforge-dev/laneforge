import { t } from "@/i18n";
import type { AgentEvent } from "../../api/types/agents";
import { buildTimeline, type TimelineItem } from "../timeline/buildTimeline";
import type { TimelineAgent } from "../timeline/orderPrompts";
import { toolSummary } from "../timeline/tools/normalizeTool";
import { relativeToRoot } from "../timeline/laneFiles";
import { formatTokens } from "../../lib/format";
import type { LaneEntry, LaneStatus, RepositoryLanes } from "./laneModel";
import { laneNeedsYou } from "./laneNeedsYou";

interface CockpitGroup {
  key: string;
  name: string;
  lanes: LaneEntry[];
  needsYou: number;
}

export type ChatEntry =
  | { kind: "user"; key: string; text: string; at: string }
  | { kind: "agent"; key: string; text: string; at: string }
  | { kind: "tool"; key: string; title: string; detail: string | null; path: string | null; failed: boolean }
  | { kind: "error"; key: string; text: string };

export function laneKey(lane: Pick<LaneEntry, "repositoryId" | "id">): string {
  return `${lane.repositoryId}:${lane.id}`;
}

const homeStatusOrder: Record<LaneStatus, number> = { waiting: 0, running: 1, failed: 2, unread: 3, idle: 4, deleting: 5 };

export function homeLanes(groups: RepositoryLanes[]): LaneEntry[] {
  return groups.flatMap((group) =>
    group.lanes
      .filter((lane) => !lane.archived)
      .sort((left, right) => homeStatusOrder[left.status] - homeStatusOrder[right.status] || left.name.localeCompare(right.name))
  );
}

export function cockpitGroups(lanes: LaneEntry[]): CockpitGroup[] {
  const groups = new Map<string, CockpitGroup>();
  for (const lane of lanes) {
    const group = groups.get(lane.repositoryId) ?? { key: lane.repositoryId, name: lane.repositoryName, lanes: [], needsYou: 0 };
    group.lanes.push(lane);
    group.needsYou += laneNeedsYou(lane) ? 1 : 0;
    groups.set(lane.repositoryId, group);
  }

  return [...groups.values()];
}

function laneRelative(path: string, root: string | null): string {
  return relativeToRoot(root, path) ?? path;
}

function entryOf(item: TimelineItem, at: string, root: string | null): ChatEntry | null {
  switch (item.kind) {
    case "prompt":
      return { kind: "user", key: item.key, text: item.text, at };
    case "text":
      return { kind: "agent", key: item.key, text: item.text, at };
    case "tool": {
      const { label, target } = toolSummary(item.name, item.input);
      const relative = target ? relativeToRoot(root, target) : null;
      return { kind: "tool", key: item.key, title: label, detail: relative ?? target, path: relative ? target : null, failed: item.isError };
    }
    case "files":
      return {
        kind: "tool",
        key: item.key,
        title: t("cockpit.chat.filesChanged", { count: item.paths.length }),
        detail: item.paths.slice(0, 3).map((path) => laneRelative(path, root)).join(" · "),
        path: item.paths.length === 1 ? item.paths[0] : null,
        failed: false
      };
    case "error":
      return { kind: "error", key: item.key, text: item.text };
    default:
      return null;
  }
}

const eventsPerEntry = 8;

function chatEntries(events: AgentEvent[], root: string | null, agent?: TimelineAgent): ChatEntry[] {
  const times = new Map(events.map((event) => [String(event.sequence), event.createdAt]));
  return buildTimeline(events, null, agent)
    .map((item) => entryOf(item, times.get(item.key) ?? "", root))
    .filter((entry): entry is ChatEntry => entry !== null);
}

function withoutDetachedResults(events: AgentEvent[]): AgentEvent[] {
  const uses = new Set(events.flatMap((event) => (event.kind === "ToolUse" && event.toolUseId ? [event.toolUseId] : [])));
  return events.filter((event) => event.kind !== "ToolResult" || !event.toolUseId || uses.has(event.toolUseId));
}

export function chatTail(events: AgentEvent[], limit: number, root: string | null = null, agent?: TimelineAgent): ChatEntry[] {
  let size = Math.min(events.length, Math.max(limit, 1) * eventsPerEntry);
  for (;;) {
    if (size >= events.length) {
      return chatEntries(events, root, agent).slice(-limit);
    }

    const entries = chatEntries(withoutDetachedResults(events.slice(events.length - size)), root, agent);
    if (entries.length > limit) {
      return entries.slice(-limit);
    }

    size *= 2;
  }
}

interface ContextUsage {
  tokens: number;
  window: number;
  percent: number;
}

export function contextUsage(events: AgentEvent[]): ContextUsage | null {
  for (let index = events.length - 1; index >= 0; index--) {
    const usage = events[index].usage;
    if (usage?.contextTokens && usage.contextWindow) {
      return { tokens: usage.contextTokens, window: usage.contextWindow, percent: Math.round((usage.contextTokens / usage.contextWindow) * 100) };
    }
  }

  return null;
}

export function contextHint(usage: ContextUsage): string {
  return t("agent.context.hint", { used: formatTokens(usage.tokens), window: formatTokens(usage.window) });
}
