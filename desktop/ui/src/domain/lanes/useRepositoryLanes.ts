import { useCallback } from "react";
import { useStore, useStoreSelector } from "../../state/createStore";
import type { LaneEntry } from "./laneModel";
import { repositoryLanesStore, type RepositoryLanesState } from "./repositoryLanesStore";

export function useRepositoryLanes(): RepositoryLanesState {
  return useStore(repositoryLanesStore);
}

export function useLane(key: string): LaneEntry | undefined {
  return useStoreSelector(repositoryLanesStore, useCallback((state: RepositoryLanesState) => state.byKey.get(key), [key]));
}
