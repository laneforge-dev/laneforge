import type { LaneGitOperation } from "../../api/types/laneGit";
import type { Lane } from "../../api/types/radar";
import { t } from "@/i18n";
import { resolvePrompt } from "../laneGit/laneGitActions";

export interface LaneBaseConflict {
  baseBranch: string;
  files: string[];
}

export interface LaneMergeConflict {
  operation: Exclude<LaneGitOperation, "None">;
  files: number;
}

const firstSeen = new Map<string, string>();

export function operationConflict(operation: LaneGitOperation | undefined, conflictedFiles: number): LaneMergeConflict | null {
  return operation === "Merge" || operation === "Rebase" ? { operation, files: conflictedFiles } : null;
}

export function laneMergeConflict(lane: Lane | null | undefined): LaneMergeConflict | null {
  return lane && lane.kind === "Branch" ? operationConflict(lane.operation, lane.conflictCount ?? 0) : null;
}

export function operationProgressText(conflict: LaneMergeConflict): string {
  return t(conflict.operation === "Rebase" ? "repositories.lane.git.chip.rebase" : "repositories.lane.git.chip.merge", { count: conflict.files });
}

export function mergeConflictText(conflict: LaneMergeConflict): string {
  return conflict.files > 0 ? t("radar.lanes.state.conflict", { count: conflict.files }) : operationProgressText(conflict);
}

export function laneBaseConflict(lane: Lane | null | undefined): LaneBaseConflict | null {
  if (!lane || lane.kind !== "Branch" || (lane.operation ?? "None") !== "None") {
    return null;
  }

  const files = lane.baseConflictFiles ?? [];
  return files.length > 0 ? { baseBranch: lane.baseBranch, files } : null;
}

export function baseConflictSince(lane: Lane, now: () => string = () => new Date().toISOString()): string {
  const key = `${lane.id}:${lane.headCommit}`;
  const known = firstSeen.get(key);
  if (known) {
    return known;
  }

  const seen = now();
  firstSeen.set(key, seen);
  return seen;
}

export function baseConflictText(conflict: LaneBaseConflict): string {
  return t("radar.lanes.state.baseConflict", { base: conflict.baseBranch, count: conflict.files.length });
}

export function laneConflictLabel(lane: Lane | null | undefined): string | null {
  if (!lane) {
    return null;
  }

  const merge = operationConflict(lane.operation, lane.conflictCount ?? 0);
  if (merge) {
    return mergeConflictText(merge);
  }

  const conflict = laneBaseConflict(lane);
  return conflict ? baseConflictText(conflict) : null;
}

export function baseConflictPrompt(conflict: LaneBaseConflict): string {
  return resolvePrompt(conflict.baseBranch, conflict.files, t("repositories.lane.git.update.title"));
}
