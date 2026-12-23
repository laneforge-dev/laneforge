import type { Lane, RadarSnapshot } from "../api/types/radar";

const listingLimitMs = 20_000;

const createdLanes = new Map<string, { lane: Lane; until: number }>();

export function keepUntilListed(lane: Lane): void {
  createdLanes.set(lane.id, { lane, until: Date.now() + listingLimitMs });
}

export function withCreatedLanes(snapshot: RadarSnapshot): RadarSnapshot {
  const listed = new Set(snapshot.lanes.map((lane) => lane.id));
  for (const [id, { until }] of createdLanes) {
    if (listed.has(id) || until < Date.now()) {
      createdLanes.delete(id);
    }
  }

  const missing = [...createdLanes.values()].map(({ lane }) => lane).filter((lane) => lane.repositoryId === snapshot.repositoryId);
  return missing.length === 0 ? snapshot : { ...snapshot, lanes: [...snapshot.lanes, ...missing] };
}
