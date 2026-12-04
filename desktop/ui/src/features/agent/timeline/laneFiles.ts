import type { Lane, RadarSnapshot } from "../../../api/types/radar";

export interface LaneContext {
  repositoryId: string;
  lane: Lane;
  overlapping: Map<string, string[]>;
}

export function findLaneContext(snapshot: RadarSnapshot | undefined, cwd: string): LaneContext | null {
  if (!snapshot) {
    return null;
  }

  const lane = snapshot.lanes
    .filter((candidate) => candidate.worktreePath && isUnder(cwd, candidate.worktreePath))
    .sort((left, right) => (right.worktreePath?.length ?? 0) - (left.worktreePath?.length ?? 0))[0];
  if (!lane) {
    return null;
  }

  const overlapping = new Map<string, string[]>();
  snapshot.overlaps
    .filter((overlap) => overlap.lanes.some((entry) => entry.laneId === lane.id))
    .forEach((overlap) =>
      overlapping.set(
        overlap.path,
        overlap.lanes.filter((entry) => entry.laneId !== lane.id).map((entry) => entry.laneName)
      )
    );
  return { repositoryId: snapshot.repositoryId, lane, overlapping };
}

export function relativeToLane(context: LaneContext | null, absolutePath: string): string | null {
  const root = context?.lane.worktreePath;
  if (!root) {
    return null;
  }

  const normalizedRoot = stripPrivate(root.replace(/\/+$/, ""));
  const normalizedPath = stripPrivate(absolutePath);
  return normalizedPath.startsWith(`${normalizedRoot}/`) ? normalizedPath.slice(normalizedRoot.length + 1) : null;
}

function isUnder(path: string, root: string): boolean {
  const normalizedRoot = stripPrivate(root.replace(/\/+$/, ""));
  const normalizedPath = stripPrivate(path.replace(/\/+$/, ""));
  return normalizedPath === normalizedRoot || normalizedPath.startsWith(`${normalizedRoot}/`);
}

function stripPrivate(path: string): string {
  return path.startsWith("/private/") ? path.slice("/private".length) : path;
}
