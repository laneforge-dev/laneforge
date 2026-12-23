import type { PendingInput } from "../../../api/types/pendingInputs";
import { laneNeedsYou } from "../../../domain/lanes/laneNeedsYou";
import type { RadarLaneModel, RadarRepoModel } from "../../../domain/radar/workspaceRadar";

export type LaneStatusFilter = "needsYou" | "running" | "idle" | "noAgent";

export type LaneRiskFilter = "high" | "low" | "clear";

export interface RadarFilter {
  statuses: ReadonlySet<LaneStatusFilter>;
  agents: ReadonlySet<string>;
  risks: ReadonlySet<LaneRiskFilter>;
}

export type RadarFilterDimension = keyof RadarFilter;

export const laneStatusFilters: readonly LaneStatusFilter[] = ["needsYou", "running", "idle", "noAgent"];

export const laneRiskFilters: readonly LaneRiskFilter[] = ["high", "low", "clear"];

export const emptyRadarFilter: RadarFilter = { statuses: new Set(), agents: new Set(), risks: new Set() };

export function laneStatusOf(lane: RadarLaneModel, pending: Map<string, PendingInput>): LaneStatusFilter {
  const running = lane.agent?.status === "Running" || lane.agent?.status === "Starting";
  const waiting = lane.agent !== null && pending.has(lane.agent.id);
  if (laneNeedsYou({ status: waiting ? "waiting" : running ? "running" : "idle", radarLane: lane.lane })) {
    return "needsYou";
  }

  if (!lane.agent) {
    return "noAgent";
  }

  return running ? "running" : "idle";
}

function laneRiskOf(lane: RadarLaneModel): LaneRiskFilter {
  return lane.risk ?? "clear";
}

export function activeFilterCount(filter: RadarFilter): number {
  return filter.statuses.size + filter.agents.size + filter.risks.size;
}

function matchesRadarFilter(lane: RadarLaneModel, filter: RadarFilter, pending: Map<string, PendingInput>): boolean {
  if (lane.isMain) {
    return activeFilterCount(filter) === 0;
  }

  return (
    (filter.statuses.size === 0 || filter.statuses.has(laneStatusOf(lane, pending))) &&
    (filter.agents.size === 0 || (lane.agent !== null && filter.agents.has(lane.agent.agentId))) &&
    (filter.risks.size === 0 || filter.risks.has(laneRiskOf(lane)))
  );
}

export function filterRadarRepo(repo: RadarRepoModel, filter: RadarFilter, pending: Map<string, PendingInput>): RadarRepoModel {
  if (activeFilterCount(filter) === 0) {
    return repo;
  }

  return { ...repo, lanes: repo.lanes.filter((lane) => matchesRadarFilter(lane, filter, pending)) };
}

export function laneAgentIds(repos: RadarRepoModel[]): string[] {
  const ids = new Set<string>();
  for (const repo of repos) {
    for (const lane of repo.lanes) {
      if (lane.agent) {
        ids.add(lane.agent.agentId);
      }
    }
  }

  return [...ids].sort();
}

export function toggleFilterValue<K extends RadarFilterDimension>(filter: RadarFilter, dimension: K, value: string): RadarFilter {
  const next = new Set<string>(filter[dimension] as ReadonlySet<string>);
  if (!next.delete(value)) {
    next.add(value);
  }

  return { ...filter, [dimension]: next };
}
