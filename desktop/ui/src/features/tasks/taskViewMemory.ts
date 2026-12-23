import { useEffect, useState, type Dispatch, type SetStateAction } from "react";
import type { TaskStatus } from "../../api/types/tasks";
import { emptyTaskFilter, type TaskFilter } from "../../domain/tasks/taskFilter";
import type { RemovedTasksKind } from "../../router/route";

export type TasksView = "board" | "list";

export type RemovedKind = RemovedTasksKind;

interface TaskViewState {
  view: TasksView;
  filter: TaskFilter;
  collapsed: TaskStatus[];
  removed: RemovedKind | null;
}

const remembered = new Map<string, TaskViewState>();

function scopeOf(repositoryId: string | undefined): string {
  return repositoryId ?? "";
}

function initialViewState(repositoryId: string | undefined): TaskViewState {
  return remembered.get(scopeOf(repositoryId)) ?? { view: "board", filter: { ...emptyTaskFilter, repositoryId: repositoryId ?? null }, collapsed: ["done", "cancelled"], removed: null };
}

export function forgetTaskViews(): void {
  remembered.clear();
}

export function useRememberedState<K extends keyof TaskViewState>(repositoryId: string | undefined, key: K): [TaskViewState[K], Dispatch<SetStateAction<TaskViewState[K]>>] {
  const [value, setValue] = useState<TaskViewState[K]>(() => initialViewState(repositoryId)[key]);

  useEffect(() => {
    const scope = scopeOf(repositoryId);
    remembered.set(scope, { ...initialViewState(repositoryId), [key]: value });
  }, [repositoryId, key, value]);

  return [value, setValue];
}
