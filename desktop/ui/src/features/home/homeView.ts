import { cockpitGroups, homeLanes, laneKey } from "../../domain/lanes/cockpitLanes";
import type { RepositoryLanes } from "../../domain/lanes/laneModel";
import { filterCounts, showsLane, type LaneStateFilter } from "./laneFilter";
import { inHeldOrder } from "./useOrderHeldUnderPointer";

interface HomeGroup {
  key: string;
  name: string;
  needsYou: number;
  laneKeys: string[];
}

export interface HomeView {
  laneCount: number;
  loading: boolean;
  counts: Record<LaneStateFilter, number>;
  groups: HomeGroup[];
}

export function homeView(
  repositoryLanes: RepositoryLanes[],
  filter: ReadonlySet<LaneStateFilter>,
  query: string,
  heldKeys: string[] | null
): HomeView {
  const lanes = inHeldOrder(homeLanes(repositoryLanes), heldKeys);
  const visible = lanes.filter((lane) => showsLane(lane, filter, query));
  return {
    laneCount: lanes.length,
    loading: repositoryLanes.some((group) => group.loading),
    counts: filterCounts(lanes, query),
    groups: cockpitGroups(visible).map((group) => ({ key: group.key, name: group.name, needsYou: group.needsYou, laneKeys: group.lanes.map(laneKey) }))
  };
}
