import { useMemo } from "react";
import type { TaskContract } from "../../api/types/tasks";
import type { LaneEntry } from "../../domain/lanes/laneModel";
import { useRepositoryLanes } from "../../domain/lanes/useRepositoryLanes";

export function useLaneLookup(): Map<string, LaneEntry> {
  const { groups } = useRepositoryLanes();
  return useMemo(() => new Map(groups.flatMap((group) => group.lanes).map((lane) => [lane.id, lane])), [groups]);
}

export function linkedLanes(task: Pick<TaskContract, "laneIds">, lanes: Map<string, LaneEntry>): LaneEntry[] {
  return task.laneIds.flatMap((laneId) => lanes.get(laneId) ?? []);
}
