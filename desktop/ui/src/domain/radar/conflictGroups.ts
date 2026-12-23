import type { ConflictView } from "./radarLanes";

type ConflictLane = ConflictView["lanes"][number];

export interface ConflictGroup {
  key: string;
  lanes: ConflictLane[];
  paths: string[];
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
