import type { TaskContract, TaskStatus } from "../../api/types/tasks";
import { createStore } from "../../state/createStore";

export interface NewTaskRequest {
  repositoryId: string | null;
  status: TaskStatus;
  title?: string;
  onCreated?: (task: TaskContract) => void;
  onClosed?: () => void;
}

export const newTaskStore = createStore<NewTaskRequest | null>(null);

export const lastTaskRepositoryKey = "laneforge.tasks.lastRepository";

export function openNewTask(request: NewTaskRequest): void {
  newTaskStore.set(request);
}

export function closeNewTask(): void {
  newTaskStore.set(null);
}

function lastTaskRepository(): string | null {
  try {
    return typeof localStorage === "undefined" ? null : localStorage.getItem(lastTaskRepositoryKey);
  } catch {
    return null;
  }
}

export function rememberTaskRepository(repositoryId: string): void {
  try {
    localStorage.setItem(lastTaskRepositoryKey, repositoryId);
  } catch {
    return;
  }
}

export function initialTaskRepository(requested: string | null, repositoryIds: readonly string[]): string {
  const known = (candidate: string | null): candidate is string => candidate !== null && repositoryIds.includes(candidate);
  if (known(requested)) {
    return requested;
  }

  const last = lastTaskRepository();
  if (known(last)) {
    return last;
  }

  return repositoryIds.length === 1 ? repositoryIds[0] : "";
}
