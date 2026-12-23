import { matchesLane, type LaneEntry, type LaneStatus } from "../../domain/lanes/laneModel";
import { laneNeedsYou } from "../../domain/lanes/laneNeedsYou";

export type LaneStateFilter = "needs-you" | "running" | "review" | "ready";

export const laneStateFilters: LaneStateFilter[] = ["needs-you", "running", "review", "ready"];

export const noLaneStateFilter: ReadonlySet<LaneStateFilter> = new Set();

const filterOfStatus: Record<LaneStatus, LaneStateFilter> = {
  waiting: "needs-you",
  running: "running",
  unread: "review",
  idle: "ready",
  failed: "ready",
  deleting: "ready"
};

function laneFilterOf(lane: LaneEntry): LaneStateFilter {
  return laneNeedsYou(lane) ? "needs-you" : filterOfStatus[lane.status];
}

export function filterCounts(lanes: LaneEntry[], query = ""): Record<LaneStateFilter, number> {
  const counts: Record<LaneStateFilter, number> = { "needs-you": 0, running: 0, review: 0, ready: 0 };
  for (const lane of lanes) {
    if (matchesLane(lane, query)) {
      counts[laneFilterOf(lane)] += 1;
    }
  }

  return counts;
}

export function toggleLaneState(filter: ReadonlySet<LaneStateFilter>, value: LaneStateFilter): ReadonlySet<LaneStateFilter> {
  const next = new Set(filter);
  if (!next.delete(value)) {
    next.add(value);
  }

  return next;
}

export function showsLane(lane: LaneEntry, filter: ReadonlySet<LaneStateFilter>, query: string): boolean {
  return (filter.size === 0 || filter.has(laneFilterOf(lane))) && matchesLane(lane, query);
}
