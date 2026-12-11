import type { AgentEvent } from "../../api/types/agents";
import { buildTimeline, type TimelineItem } from "../agent/timeline/buildTimeline";
import { toolSummary } from "../agent/timeline/tools/normalizeTool";
import { activeLanes, currentRun, type LaneEntry, type RepositoryLanes } from "../repositories/laneModel";

export interface CockpitGroup {
  key: string;
  name: string;
  lanes: LaneEntry[];
  needsYou: number;
}

export type ChatEntry =
  | { kind: "user"; key: string; text: string; at: string }
  | { kind: "agent"; key: string; text: string; at: string }
  | { kind: "tool"; key: string; title: string; detail: string | null; failed: boolean }
  | { kind: "error"; key: string; text: string };

export function laneKey(lane: LaneEntry): string {
  return `${lane.repositoryId}:${lane.id}`;
}

function isReadyForPrompt(lane: LaneEntry, pending: ReadonlySet<string>): boolean {
  const run = currentRun(lane, pending);
  return !lane.archived
    && !lane.isMain
    && run?.kind === "Managed"
    && (run.status === "Idle" || run.status === "Resumable")
    && !run.archivedAt;
}

export function cockpitLanes(groups: RepositoryLanes[], pending: ReadonlySet<string>): LaneEntry[] {
  const active = activeLanes(groups);
  const shown = new Set(active);
  const ready = groups
    .flatMap((group) => group.lanes)
    .filter((lane) => !shown.has(lane) && isReadyForPrompt(lane, pending))
    .sort((left, right) => left.repositoryName.localeCompare(right.repositoryName) || left.name.localeCompare(right.name));
  return [...active, ...ready];
}

export function cockpitGroups(lanes: LaneEntry[]): CockpitGroup[] {
  const groups = new Map<string, CockpitGroup>();
  for (const lane of lanes) {
    const group = groups.get(lane.repositoryId) ?? { key: lane.repositoryId, name: lane.repositoryName, lanes: [], needsYou: 0 };
    group.lanes.push(lane);
    group.needsYou += lane.status === "waiting" ? 1 : 0;
    groups.set(lane.repositoryId, group);
  }

  return [...groups.values()];
}

function entryOf(item: TimelineItem, at: string): ChatEntry | null {
  switch (item.kind) {
    case "prompt":
      return { kind: "user", key: item.key, text: item.text, at };
    case "text":
      return { kind: "agent", key: item.key, text: item.text, at };
    case "tool": {
      const { label, target } = toolSummary(item.name, item.input);
      return { kind: "tool", key: item.key, title: label, detail: target, failed: item.isError };
    }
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
