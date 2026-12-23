import { createStore } from "../../state/createStore";
import { radarStore } from "../../state/stores";
import { repositoryLaneKey, withKey } from "./laneKeySet";

const laneArrivalLimitMs = 20_000;

export const arrivingLanesStore = createStore<ReadonlySet<string>>(new Set());

function setArriving(key: string, arriving: boolean): void {
  arrivingLanesStore.set((current) => withKey(current, key, arriving));
}

export function laneArrival(repositoryId: string, laneId: string, limitMs: number = laneArrivalLimitMs): Promise<void> {
  const isKnown = () => radarStore.get()[repositoryId]?.lanes.some((lane) => lane.id === laneId) ?? false;
  if (isKnown()) {
    return Promise.resolve();
  }

  const key = repositoryLaneKey(repositoryId, laneId);
  setArriving(key, true);
  return new Promise((resolve) => {
    const finish = () => {
      window.clearTimeout(limit);
      unsubscribe();
      setArriving(key, false);
      resolve();
    };
    const limit = window.setTimeout(finish, limitMs);
    const unsubscribe = radarStore.subscribe(() => {
      if (isKnown()) {
        finish();
      }
    });
  });
}
