import { useSyncExternalStore } from "react";
import { formatRoute, parseRoute, type RemovedTasksKind } from "../../router/route";

function subscribe(listener: () => void): () => void {
  window.addEventListener("hashchange", listener);
  return () => window.removeEventListener("hashchange", listener);
}

function snapshot(): string {
  return window.location.hash;
}

function taskIdFromHash(hash: string): string | null {
  const route = parseRoute(hash);
  return route.name === "task" ? route.taskId : null;
}

function removedKindFromHash(hash: string): RemovedTasksKind | null {
  const route = parseRoute(hash);
  return route.name === "tasks" ? (route.removed ?? null) : null;
}

export function useTaskIdFromHash(): string | null {
  return taskIdFromHash(useSyncExternalStore(subscribe, snapshot, snapshot));
}

export function useRemovedKindFromHash(): RemovedTasksKind | null {
  return removedKindFromHash(useSyncExternalStore(subscribe, snapshot, snapshot));
}

function taskHash(taskId: string): string {
  return formatRoute({ name: "task", taskId });
}

export function openTask(taskId: string): void {
  window.location.hash = taskHash(taskId);
}

export function openTasks(): void {
  window.location.hash = formatRoute({ name: "tasks" });
}

export function openRemovedTasks(kind: RemovedTasksKind): void {
  window.location.hash = formatRoute({ name: "tasks", removed: kind });
}
