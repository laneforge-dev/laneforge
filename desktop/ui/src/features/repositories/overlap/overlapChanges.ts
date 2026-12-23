import type { Overlap, RadarSnapshot } from "../../../api/types/radar";

export function newOverlaps(previous: RadarSnapshot | undefined, next: RadarSnapshot): Overlap[] {
  if (!previous) {
    return [];
  }

  const known = new Set(previous.overlaps.map(key));
  return next.overlaps.filter((overlap) => !known.has(key(overlap)));
}

function key(overlap: Overlap): string {
  return `${overlap.path}\u0000${overlap.lanes.map((lane) => lane.laneId).sort().join("\u0000")}`;
}
