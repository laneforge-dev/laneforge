import type { ConflictView } from "./radarLanes";

export type ConflictLane = ConflictView["lanes"][number];

export interface ConflictGroup {
  key: string;
  lanes: ConflictLane[];
  paths: string[];
}

const hashSuffix = /-[0-9a-f]{6}$/;

export function conflictLaneNames(conflicts: ConflictView[]): Map<string, string> {
  const labels = new Map<string, string>();
  for (const conflict of conflicts) {
    for (const lane of conflict.lanes) {
      labels.set(lane.laneId, lane.label);
    }
  }
  const stripped = new Map([...labels].map(([laneId, label]) => [laneId, label.replace(hashSuffix, "")]));
  const counts = new Map<string, number>();
  for (const name of stripped.values()) {
    counts.set(name, (counts.get(name) ?? 0) + 1);
  }
  return new Map(
    [...labels].map(([laneId, label]) => {
      const short = stripped.get(laneId) ?? label;
      return [laneId, short !== "" && counts.get(short) === 1 ? short : label];
    })
  );
}

export function groupConflicts(conflicts: ConflictView[]): ConflictGroup[] {
  const groups = new Map<string, ConflictGroup>();
  for (const conflict of conflicts) {
    const lanes = [...conflict.lanes].sort(
      (left, right) => Number(right.isMain) - Number(left.isMain) || left.label.localeCompare(right.label)
    );
    const key = lanes.map((lane) => lane.laneId).join("\u0000");
    const group = groups.get(key) ?? { key, lanes, paths: [] };
    group.paths.push(conflict.path);
    groups.set(key, group);
  }
  return [...groups.values()]
    .map((group) => ({ ...group, paths: [...group.paths].sort((left, right) => left.localeCompare(right)) }))
    .sort((left, right) => right.paths.length - left.paths.length || left.key.localeCompare(right.key));
}
