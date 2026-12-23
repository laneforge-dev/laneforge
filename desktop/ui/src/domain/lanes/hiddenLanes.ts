import type { RadarSnapshot } from "../../api/types/radar";
import { createStore } from "../../state/createStore";
import { repositoryLaneKey, withKey } from "./laneKeySet";

export const hiddenLanesStore = createStore<ReadonlySet<string>>(new Set());

export function setLaneHidden(repositoryId: string, laneId: string, hidden: boolean): void {
  hiddenLanesStore.set((current) => withKey(current, repositoryLaneKey(repositoryId, laneId), hidden));
}

export function withoutHiddenLanes(radar: Record<string, RadarSnapshot>, hidden: ReadonlySet<string>): Record<string, RadarSnapshot> {
  if (hidden.size === 0) {
    return radar;
  }

  return Object.fromEntries(
    Object.entries(radar).map(([repositoryId, snapshot]) => [
      repositoryId,
      { ...snapshot, lanes: snapshot.lanes.filter((lane) => !hidden.has(repositoryLaneKey(repositoryId, lane.id))) }
    ])
  );
}
