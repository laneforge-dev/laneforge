import type { Lane } from "../../api/types/radar";
import type { LaneEntry } from "./laneModel";

export type LaneLifecycle = "active" | "merged" | "archived";

export function isMergedLane(lane: Lane | null | undefined): boolean {
  return Boolean(lane && lane.kind === "Branch" && lane.mergedAt && lane.aheadBy === 0 && !lane.hasUncommittedChanges);
}

export function laneLifecycle(lane: LaneEntry): LaneLifecycle {
  if (lane.isMain || lane.status === "deleting") {
    return "active";
  }

  if (lane.archived) {
    return "archived";
  }

  return isMergedLane(lane.radarLane) ? "merged" : "active";
}
