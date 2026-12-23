import { laneBaseConflict, laneConflictLabel, laneMergeConflict, type LaneBaseConflict, type LaneMergeConflict } from "../radar/baseConflicts";
import type { LaneEntry } from "./laneModel";

export type LaneConflict = { kind: "merge"; conflict: LaneMergeConflict } | { kind: "base"; conflict: LaneBaseConflict };

function isBusy(lane: Pick<LaneEntry, "status">): boolean {
  return lane.status === "running" || lane.status === "deleting";
}

export function blockingConflict(lane: Pick<LaneEntry, "status" | "radarLane">): LaneConflict | null {
  if (isBusy(lane) || !lane.radarLane) {
    return null;
  }

  const merge = laneMergeConflict(lane.radarLane);
  if (merge) {
    return { kind: "merge", conflict: merge };
  }

  const base = laneBaseConflict(lane.radarLane);
  return base ? { kind: "base", conflict: base } : null;
}

export function laneNeedsYou(lane: Pick<LaneEntry, "status" | "radarLane">): boolean {
  return lane.status === "waiting" || blockingConflict(lane) !== null;
}

export function laneConflictMark(lane: Pick<LaneEntry, "status" | "radarLane">): string | null {
  return lane.status === "deleting" ? null : laneConflictLabel(lane.radarLane);
}
