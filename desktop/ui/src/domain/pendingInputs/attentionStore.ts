import { useCallback } from "react";
import { keepEqual, keepEqualItems } from "../../lib/keepEqual";
import { useStoreSelector } from "../../state/createStore";
import { createDerivedStore } from "../../state/derivedStore";
import { radarStore, repositoriesStore } from "../../state/stores";
import { homeLanes, laneKey } from "../lanes/cockpitLanes";
import { repositoryLanesStore, shownLane } from "../lanes/repositoryLanesStore";
import { attentionCount, attentionItems, type AttentionCount, type AttentionItem } from "./attentionItems";
import { pendingInputsStore } from "./pendingInputs";
import { workspaceConflicts, type WorkspaceConflict } from "./workspaceConflicts";

interface AttentionState {
  items: AttentionItem[];
  byLane: ReadonlyMap<string, AttentionItem[]>;
  count: AttentionCount;
}

interface ConflictsState {
  conflicts: WorkspaceConflict[];
  byLane: ReadonlyMap<string, WorkspaceConflict[]>;
}

const noAttention: AttentionItem[] = [];
const noConflicts: WorkspaceConflict[] = [];

function groupByLane<T>(items: T[], laneKeysOf: (item: T) => string[], previous: ReadonlyMap<string, T[]> | undefined): ReadonlyMap<string, T[]> {
  const byLane = new Map<string, T[]>();
  for (const item of items) {
    for (const key of laneKeysOf(item)) {
      byLane.set(key, [...(byLane.get(key) ?? []), item]);
    }
  }

  return new Map([...byLane].map(([key, own]) => [key, keepEqual(previous?.get(key), own)]));
}

function conflictLaneKeys(conflict: WorkspaceConflict): string[] {
  return conflict.lanes.map((lane) => laneKey({ repositoryId: conflict.repositoryId, id: lane.id }));
}

function isBetweenShownLanes(conflict: WorkspaceConflict): boolean {
  return conflictLaneKeys(conflict).every((key) => shownLane(key) !== undefined);
}

const conflictsStore = createDerivedStore<ConflictsState>([radarStore, repositoriesStore, repositoryLanesStore], (previous) => {
  const shown = workspaceConflicts(radarStore.get(), repositoriesStore.get()).filter(isBetweenShownLanes);
  const conflicts = keepEqualItems(previous?.conflicts, shown, (conflict) => conflict.key);
  if (previous && previous.conflicts === conflicts) {
    return previous;
  }

  return { conflicts, byLane: groupByLane(conflicts, conflictLaneKeys, previous?.byLane) };
});

export const attentionStore = createDerivedStore<AttentionState>([pendingInputsStore, repositoryLanesStore, conflictsStore], (previous) => {
  const { groups, bySession } = repositoryLanesStore.get();
  const next = attentionItems(pendingInputsStore.get(), bySession, homeLanes(groups), conflictsStore.get().conflicts);
  const items = keepEqualItems(previous?.items, next, (item) => item.key);
  if (previous && previous.items === items) {
    return previous;
  }

  return {
    items,
    byLane: groupByLane(items, (item) => [item.laneKey], previous?.byLane),
    count: keepEqual(previous?.count, attentionCount(items))
  };
});

export function useAttentionCount(): AttentionCount {
  return useStoreSelector(attentionStore, (state) => state.count);
}

export function useLaneAttention(key: string): AttentionItem[] {
  return useStoreSelector(attentionStore, useCallback((state: AttentionState) => state.byLane.get(key) ?? noAttention, [key]));
}

export function useLaneConflicts(key: string): WorkspaceConflict[] {
  return useStoreSelector(conflictsStore, useCallback((state: ConflictsState) => state.byLane.get(key) ?? noConflicts, [key]));
}
