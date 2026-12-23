import type { RadarSnapshot } from "../../api/types/radar";
import type { Repository } from "../../api/types/repositories";

interface ConflictLaneRef {
  id: string;
  name: string;
}

export interface WorkspaceConflict {
  key: string;
  repositoryId: string;
  repositoryName: string;
  lanes: [ConflictLaneRef, ConflictLaneRef];
  paths: string[];
  since: string;
  highRisk: boolean;
  summary: string | null;
}

const firstSeen = new Map<string, string>();

function seenSince(key: string, analyzedAt: string): string {
  const known = firstSeen.get(key);
  if (known && known <= analyzedAt) {
    return known;
  }

  firstSeen.set(key, analyzedAt);
  return analyzedAt;
}

export function workspaceConflicts(radar: Record<string, RadarSnapshot>, repositories: Repository[]): WorkspaceConflict[] {
  const conflicts = new Map<string, WorkspaceConflict>();
  for (const repository of repositories) {
    const snapshot = radar[repository.id];
    if (!snapshot) {
      continue;
    }

    const main = new Set(snapshot.lanes.filter((lane) => lane.kind === "Main").map((lane) => lane.id));
    for (const overlap of snapshot.overlaps) {
      const lanes = overlap.lanes.filter((lane) => !main.has(lane.laneId)).sort((left, right) => left.laneName.localeCompare(right.laneName));
      for (let first = 0; first < lanes.length; first++) {
        for (let second = first + 1; second < lanes.length; second++) {
          const pair: [ConflictLaneRef, ConflictLaneRef] = [
            { id: lanes[first].laneId, name: lanes[first].laneName },
            { id: lanes[second].laneId, name: lanes[second].laneName }
          ];
          const key = `${repository.id}:${pair[0].id}:${pair[1].id}`;
          const conflict = conflicts.get(key) ?? {
            key,
            repositoryId: repository.id,
            repositoryName: repository.name,
            lanes: pair,
            paths: [],
            since: seenSince(key, snapshot.analyzedAt),
            highRisk: false,
            summary: null
          };
          conflict.paths.push(overlap.path);
          conflict.highRisk ||= overlap.risk === "High";
          conflict.summary ??= overlap.summary.text || null;
          conflicts.set(key, conflict);
        }
      }
    }
  }

  return [...conflicts.values()].sort(
    (left, right) => Number(right.highRisk) - Number(left.highRisk) || right.paths.length - left.paths.length || left.key.localeCompare(right.key)
  );
}
