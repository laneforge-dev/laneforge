import type { PendingInput } from "../../api/types/pendingInputs";
import { laneKey } from "../lanes/cockpitLanes";
import type { LaneEntry } from "../lanes/laneModel";
import { blockingConflict } from "../lanes/laneNeedsYou";
import { baseConflictSince, type LaneBaseConflict, type LaneMergeConflict } from "../radar/baseConflicts";
import type { WorkspaceConflict } from "./workspaceConflicts";

export type AttentionItem =
  | { kind: "input"; key: string; laneKey: string; lane: LaneEntry; input: PendingInput; at: string }
  | { kind: "baseConflict"; key: string; laneKey: string; lane: LaneEntry; conflict: LaneBaseConflict; at: string }
  | { kind: "mergeConflict"; key: string; laneKey: string; lane: LaneEntry; conflict: LaneMergeConflict; at: string }
  | { kind: "overlap"; key: string; laneKey: string; overlap: WorkspaceConflict; at: string };

export interface AttentionCount {
  lanes: number;
  decisions: number;
  conflicts: number;
}

export function needsYou(item: AttentionItem): boolean {
  return item.kind !== "overlap";
}

export function attentionItems(
  inputs: PendingInput[],
  bySession: Map<string, LaneEntry>,
  lanes: LaneEntry[] = [],
  overlaps: WorkspaceConflict[] = []
): AttentionItem[] {
  const requests = inputs.flatMap<AttentionItem>((input) => {
    const lane = bySession.get(input.sessionId);
    return lane ? [{ kind: "input", key: `input:${input.id}`, laneKey: laneKey(lane), lane, input, at: input.createdAt }] : [];
  });
  const blocked = lanes.flatMap<AttentionItem>((lane) => {
    const found = blockingConflict(lane);
    if (!found || !lane.radarLane) {
      return [];
    }

    const at = baseConflictSince(lane.radarLane);
    return found.kind === "merge"
      ? [{ kind: "mergeConflict", key: `merge:${laneKey(lane)}`, laneKey: laneKey(lane), lane, conflict: found.conflict, at }]
      : [{ kind: "baseConflict", key: `base:${laneKey(lane)}`, laneKey: laneKey(lane), lane, conflict: found.conflict, at }];
  });
  const shared = overlaps.map<AttentionItem>((overlap) => ({
    kind: "overlap",
    key: `overlap:${overlap.key}`,
    laneKey: `${overlap.repositoryId}:${overlap.lanes[0].id}`,
    overlap,
    at: overlap.since
  }));
  return [...requests, ...blocked, ...shared];
}

export function attentionCount(items: AttentionItem[]): AttentionCount {
  const decisions = items.filter((item) => item.kind === "input").length;
  const needing = items.filter(needsYou);
  return { lanes: new Set(needing.map((item) => item.laneKey)).size, decisions, conflicts: needing.length - decisions };
}
