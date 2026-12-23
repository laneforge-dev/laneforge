import { useCallback, useEffect, useState } from "react";
import { homeLanes, laneKey } from "../../domain/lanes/cockpitLanes";
import type { LaneEntry } from "../../domain/lanes/laneModel";
import { repositoryLanesStore, type RepositoryLanesState } from "../../domain/lanes/repositoryLanesStore";
import { useStoreSelector } from "../../state/createStore";

function hasNoLanes({ groups }: RepositoryLanesState): boolean {
  return groups.every((group) => group.lanes.every((lane) => lane.archived));
}

export function inHeldOrder(sorted: LaneEntry[], heldKeys: string[] | null): LaneEntry[] {
  if (!heldKeys) {
    return sorted;
  }

  const positions = new Map(heldKeys.map((key, index) => [key, index]));
  const position = (lane: LaneEntry) => positions.get(laneKey(lane)) ?? heldKeys.length;
  return [...sorted].sort((left, right) => position(left) - position(right));
}

export function orderedLaneKeys(heldKeys: string[] | null): string[] {
  return inHeldOrder(homeLanes(repositoryLanesStore.get().groups), heldKeys).map(laneKey);
}

export function useOrderHeldUnderPointer() {
  const [heldKeys, setHeldKeys] = useState<string[] | null>(null);
  const empty = useStoreSelector(repositoryLanesStore, hasNoLanes);

  useEffect(() => {
    if (empty) {
      setHeldKeys(null);
    }
  }, [empty]);

  const hold = useCallback(() => setHeldKeys(orderedLaneKeys), []);
  const release = useCallback(() => setHeldKeys(null), []);

  return { heldKeys, hold, release };
}
