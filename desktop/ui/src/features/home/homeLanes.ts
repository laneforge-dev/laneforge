import type { PendingInput } from "../../api/types/pendingInputs";
import type { AttentionItem } from "../../domain/pendingInputs/attentionItems";
import type { WorkspaceConflict } from "../../domain/pendingInputs/workspaceConflicts";
import type { LaneEntry } from "../../domain/lanes/laneModel";

export interface LaneChanges {
  files: number;
  additions: number;
  deletions: number;
}

export function overlapPartners(conflicts: WorkspaceConflict[], laneId: string): string[] {
  return conflicts.map(({ lanes: [first, second] }) => (first.id === laneId ? second.name : first.name));
}

export function laneChanges(lane: LaneEntry): LaneChanges {
  const files = lane.radarLane?.changedFiles ?? [];
  return {
    files: files.length,
    additions: files.reduce((sum, file) => sum + (file.additions ?? 0), 0),
    deletions: files.reduce((sum, file) => sum + (file.deletions ?? 0), 0)
  };
}

export function lastActivity(lane: LaneEntry): string | null {
  const times = lane.runs.map((run) => run.updatedAt);
  const latest = times.reduce<string | null>((current, time) => (current === null || time > current ? time : current), null);
  return latest ?? lane.radarLane?.createdAt ?? null;
}

export function requestedInputs(attention: AttentionItem[]): PendingInput[] {
  return attention.flatMap((item) => (item.kind === "input" ? [item.input] : []));
}

export function nextWaitingKey(ordered: string[], waiting: ReadonlySet<string>, current: string | null): string | null {
  if (waiting.size === 0) {
    return null;
  }

  const start = current === null ? -1 : ordered.indexOf(current);
  for (let step = 1; step <= ordered.length; step++) {
    const key = ordered[(start + step + ordered.length) % ordered.length];
    if (waiting.has(key)) {
      return key;
    }
  }

  return null;
}

export function movedKey(ordered: string[], current: string | null, step: 1 | -1): string | null {
  if (ordered.length === 0) {
    return null;
  }

  const index = current === null ? -1 : ordered.indexOf(current);
  if (index < 0) {
    return step > 0 ? ordered[0] : ordered[ordered.length - 1];
  }

  return ordered[Math.min(ordered.length - 1, Math.max(0, index + step))];
}
