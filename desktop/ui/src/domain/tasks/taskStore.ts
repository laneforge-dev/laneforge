import { useEffect } from "react";
import { toast } from "sonner";
import { ApiError } from "../../api/apiError";
import type {
  CreateTaskRequest,
  GitHubIssue,
  StartTaskLaneRequest,
  StartTaskLaneResponse,
  TaskContract,
  TaskLabel,
  TaskPage,
  TaskStateAction,
  TaskStatus,
  UpdateLabelRequest,
  UpdateTaskRequest
} from "../../api/types/tasks";
import type { Repository, RepositoryTaskPrefix } from "../../api/types/repositories";
import { formatProblem, t } from "@/i18n";
import { createStore, useStore } from "../../state/createStore";
import { hostStore, repositoriesStore, requireClient } from "../../state/stores";
import { countChecklist, setChecklistItem } from "./checklist";
import { columnTasks, placeRank, rankNeighbours, type RankNeighbours } from "./taskOrder";
import { taskKey, taskStatusLabel } from "./taskLabels";
import { trashDays } from "./taskRetention";

export interface TasksState {
  byId: Record<string, TaskContract>;
  loaded: boolean;
  loading: boolean;
  error: string | null;
}

export const initialTasksState: TasksState = { byId: {}, loaded: false, loading: false, error: null };

export const tasksStore = createStore<TasksState>(initialTasksState);

export const labelsStore = createStore<Record<string, TaskLabel[]>>({});

let pending: Promise<void> | null = null;
let removedDuringLoad: Set<string> | null = null;
let storedDuringLoad: Set<string> | null = null;
let loadStartedAt = Number.NEGATIVE_INFINITY;
const editQueues = new Map<string, Promise<unknown>>();
const optimisticEdits = new Map<string, { revision: number; count: number }>();

export function taskProblem(error: unknown, fallback: string): string {
  if (error instanceof ApiError) {
    return formatProblem(error);
  }

  return error instanceof Error && error.message ? error.message : fallback;
}

function isActive(task: TaskContract): boolean {
  return task.archivedAt === null && task.deletedAt === null;
}

function conflictCurrent(error: unknown): TaskContract | null {
  if (!(error instanceof ApiError) || error.status !== 409) {
    return null;
  }

  const extensions = error.body.extensions as Record<string, unknown> | undefined;
  const current = (error.body.current ?? extensions?.current) as TaskContract | undefined;
  return current && typeof current === "object" && typeof current.id === "string" ? current : null;
}

function supersededByOptimisticEdit(task: TaskContract): boolean {
  const edit = optimisticEdits.get(task.id);
  return edit !== undefined && task.revision <= edit.revision;
}

function holdOptimisticEdit(task: TaskContract): () => void {
  const current = optimisticEdits.get(task.id);
  optimisticEdits.set(task.id, { revision: Math.max(current?.revision ?? task.revision, task.revision), count: (current?.count ?? 0) + 1 });
  let released = false;
  return () => {
    if (released) {
      return;
    }
    released = true;
    const edit = optimisticEdits.get(task.id);
    if (!edit) {
      return;
    }
    if (edit.count > 1) {
      optimisticEdits.set(task.id, { ...edit, count: edit.count - 1 });
    } else {
      optimisticEdits.delete(task.id);
    }
  };
}

export function storeTask(task: TaskContract, force = false): void {
  tasksStore.set((state) => {
    const existing = state.byId[task.id];
    if (!force && existing && (existing.revision > task.revision || supersededByOptimisticEdit(task))) {
      return state;
    }

    storedDuringLoad?.add(task.id);
    const byId = { ...state.byId };
    if (isActive(task)) {
      byId[task.id] = task;
    } else {
      delete byId[task.id];
    }
    return { ...state, byId };
  });
}

const pendingTaskRequests = new Map<string, Promise<TaskContract>>();

export function fetchTask(taskId: string): Promise<TaskContract> {
  const pending = pendingTaskRequests.get(taskId);
  if (pending) {
    return pending;
  }

  const request = requireClient()
    .getTask(taskId)
    .finally(() => pendingTaskRequests.delete(taskId));
  pendingTaskRequests.set(taskId, request);
  return request;
}

export function removeTask(taskId: string): void {
  removedDuringLoad?.add(taskId);
  tasksStore.set((state) => {
    if (!state.byId[taskId]) {
      return state;
    }

    const byId = { ...state.byId };
    delete byId[taskId];
    return { ...state, byId };
  });
}

export function forgetRepositoryTasks(repositoryId: string): void {
  labelsStore.set((current) => {
    if (!(repositoryId in current)) {
      return current;
    }

    const rest = { ...current };
    delete rest[repositoryId];
    return rest;
  });
  tasksStore.set((state) => {
    const gone = Object.values(state.byId).filter((task) => task.repositoryId === repositoryId);
    if (gone.length === 0) {
      return state;
    }

    const byId = { ...state.byId };
    for (const task of gone) {
      removedDuringLoad?.add(task.id);
      delete byId[task.id];
    }
    return { ...state, byId };
  });
}

export function linksAnyLane(laneIds: ReadonlySet<string>): boolean {
  return laneIds.size > 0 && Object.values(tasksStore.get().byId).some((task) => task.laneIds.some((laneId) => laneIds.has(laneId)));
}

export function mergeLoaded(
  current: Record<string, TaskContract>,
  loaded: TaskContract[],
  removed: ReadonlySet<string>,
  stored: ReadonlySet<string> = new Set(),
  superseded: (task: TaskContract) => boolean = supersededByOptimisticEdit
): Record<string, TaskContract> {
  const byId: Record<string, TaskContract> = {};
  for (const id of stored) {
    const local = current[id];
    if (local && !removed.has(id)) {
      byId[id] = local;
    }
  }
  for (const task of loaded) {
    if (removed.has(task.id) || !isActive(task)) {
      continue;
    }

    const local = current[task.id];
    byId[task.id] = local && (local.revision > task.revision || superseded(task)) ? local : task;
  }
  return byId;
}

export function loadTasks(): Promise<void> {
  if (pending) {
    return pending;
  }

  const removed = new Set<string>();
  const stored = new Set<string>();
  removedDuringLoad = removed;
  storedDuringLoad = stored;
  tasksStore.set((state) => ({ ...state, loading: true }));
  loadStartedAt = performance.now();
  const request = (async () => {
    try {
      const tasks = await requireClient().getTasks();
      tasksStore.set((state) => ({ byId: mergeLoaded(state.byId, tasks, removed, stored), loaded: true, loading: false, error: null }));
    } catch (error) {
      tasksStore.set((state) => ({ ...state, loading: false, error: taskProblem(error, t("tasks.loadFailed")) }));
    } finally {
      pending = null;
      if (removedDuringLoad === removed) {
        removedDuringLoad = null;
      }
      if (storedDuringLoad === stored) {
        storedDuringLoad = null;
      }
    }
  })();
  pending = request;
  return request;
}

export function tasksLoadedSince(time: number): boolean {
  return loadStartedAt >= time && (pending !== null || tasksStore.get().loaded);
}

export async function reloadLoadedTasks(): Promise<void> {
  if (tasksStore.get().loaded || tasksStore.get().error !== null) {
    await loadTasks();
  }
}

function ensureTasks(): void {
  const state = tasksStore.get();
  if (!state.loaded && !state.loading) {
    void loadTasks();
  }
}

export function useTasks(): TasksState {
  const state = useStore(tasksStore);
  const connected = useStore(hostStore).kind === "connected";

  useEffect(() => {
    if (connected) {
      ensureTasks();
    }
  }, [connected]);

  return state;
}

function showConflict(task: TaskContract): void {
  toast.warning(t("tasks.toast.conflict", { key: taskKey(task) }), { id: `task-conflict-${task.id}`, description: t("tasks.toast.conflictBody") });
}

function inOrder<T>(taskId: string, run: () => Promise<T>): Promise<T> {
  const previous = editQueues.get(taskId) ?? Promise.resolve();
  const next = previous.then(run, run);
  const settled = next.then(
    () => undefined,
    () => undefined
  );
  editQueues.set(taskId, settled);
  void settled.then(() => {
    if (editQueues.get(taskId) === settled) {
      editQueues.delete(taskId);
    }
  });
  return next;
}

function withRevision(taskId: string, call: (task: TaskContract) => Promise<TaskContract>): Promise<TaskContract | null> {
  if (!tasksStore.get().byId[taskId]) {
    return Promise.reject(new Error(t("tasks.notFound")));
  }

  return inOrder(taskId, () => sendWithRevision(taskId, call));
}

async function sendWithRevision(taskId: string, call: (task: TaskContract) => Promise<TaskContract>): Promise<TaskContract | null> {
  const task = tasksStore.get().byId[taskId];
  if (!task) {
    throw new Error(t("tasks.notFound"));
  }

  try {
    const result = await call(task);
    storeTask(result);
    return result;
  } catch (error) {
    const current = conflictCurrent(error);
    if (current) {
      storeTask(current, true);
      showConflict(current);
      return null;
    }
    throw error;
  }
}

export async function createTask(request: CreateTaskRequest): Promise<TaskContract> {
  const task = await requireClient().createTask(request);
  storeTask(task);
  return task;
}

export function updateTask(taskId: string, changes: Omit<UpdateTaskRequest, "revision">): Promise<TaskContract | null> {
  return withRevision(taskId, (task) => requireClient().updateTask(taskId, { ...changes, revision: task.revision }));
}

export async function moveTask(taskId: string, status: TaskStatus, neighbours: RankNeighbours): Promise<TaskContract | null> {
  const before = tasksStore.get().byId[taskId];
  if (!before) {
    return null;
  }

  const column = columnTasks(Object.values(tasksStore.get().byId), status).filter((task) => task.id !== taskId);
  const optimistic = { ...before, status, rank: placeRank(column, neighbours) };
  const release = holdOptimisticEdit(before);
  storeTask(optimistic, true);
  try {
    const result = await inOrder(taskId, () => requireClient().moveTask(taskId, { revision: (tasksStore.get().byId[taskId] ?? before).revision, status, ...neighbours }));
    storeTask(result);
    return result;
  } catch (error) {
    const current = conflictCurrent(error);
    if (current) {
      storeTask(current, true);
      showConflict(current);
      return null;
    }

    if (tasksStore.get().byId[taskId] === optimistic) {
      storeTask(before, true);
    }
    toast.error(t("tasks.toast.moveFailed", { key: taskKey(before) }), {
      id: `task-move-${taskId}`,
      description: t("tasks.toast.moveFailedBody", { problem: taskProblem(error, t("tasks.toast.unknown")), status: taskStatusLabel(before.status) }),
      action: { label: t("tasks.toast.retry"), onClick: () => void moveTask(taskId, status, neighbours) }
    });
    return null;
  } finally {
    release();
  }
}

export function moveTaskToStatus(taskId: string, status: TaskStatus): Promise<TaskContract | null> {
  const task = tasksStore.get().byId[taskId];
  if (!task || task.status === status) {
    return Promise.resolve(task ?? null);
  }

  const column = columnTasks(Object.values(tasksStore.get().byId), status);
  return moveTask(taskId, status, rankNeighbours(column, taskId, 0));
}

export function changeTaskState(taskId: string, action: TaskStateAction): Promise<TaskContract | null> {
  return withRevision(taskId, (task) => requireClient().changeTaskState(taskId, action, task.revision));
}

async function restoreRemoved(task: TaskContract, action: TaskStateAction): Promise<void> {
  try {
    storeTask(await requireClient().changeTaskState(task.id, action, task.revision));
  } catch (error) {
    toast.error(taskProblem(error, t("tasks.toast.unknown")));
  }
}

export const undoToastDuration = 8000;

export async function archiveTask(taskId: string): Promise<boolean> {
  const archived = await changeTaskState(taskId, "archive");
  if (!archived) {
    return false;
  }

  removeTask(taskId);
  toast.success(t("tasks.toast.archived", { key: taskKey(archived) }), {
    id: `task-archived-${taskId}`,
    duration: undoToastDuration,
    action: { label: t("tasks.toast.undo"), onClick: () => void restoreRemoved(archived, "unarchive") }
  });
  return true;
}

export async function trashTask(taskId: string): Promise<boolean> {
  const deleted = await changeTaskState(taskId, "delete");
  if (!deleted) {
    return false;
  }

  removeTask(taskId);
  toast.success(t("tasks.toast.trashed", { key: taskKey(deleted) }), {
    id: `task-trashed-${taskId}`,
    duration: undoToastDuration,
    description: t("tasks.toast.trashedBody", { days: trashDays }),
    action: { label: t("tasks.toast.undo"), onClick: () => void restoreRemoved(deleted, "restore") }
  });
  return true;
}

export async function trashArchivedTask(task: TaskContract, onUndone?: (restored: TaskContract) => void): Promise<TaskContract> {
  const deleted = await requireClient().changeTaskState(task.id, "delete", task.revision);
  removeTask(task.id);
  toast.dismiss(`task-archived-${task.id}`);
  toast.success(t("tasks.toast.trashed", { key: taskKey(deleted) }), {
    id: `task-trashed-${task.id}`,
    duration: undoToastDuration,
    description: t("tasks.toast.trashedBody", { days: trashDays }),
    action: {
      label: t("tasks.toast.undo"),
      onClick: () =>
        void requireClient()
          .changeTaskState(deleted.id, "restore", deleted.revision)
          .then((restored) => onUndone?.(restored))
          .catch((error: unknown) => toast.error(taskProblem(error, t("tasks.toast.unknown"))))
    }
  });
  return deleted;
}

export async function restoreTask(task: TaskContract): Promise<TaskContract> {
  const restored = await requireClient().changeTaskState(task.id, task.deletedAt ? "restore" : "unarchive", task.revision);
  storeTask(restored);
  toast.dismiss(`task-trashed-${task.id}`);
  toast.dismiss(`task-archived-${task.id}`);
  return restored;
}

export async function hasArchivedTasks(repositoryId?: string): Promise<boolean> {
  const page = await requireClient().getArchivedTasks(repositoryId, undefined, 1);
  return page.items.length > 0;
}

export function loadArchivedTasks(repositoryId?: string, cursor?: string): Promise<TaskPage> {
  return requireClient().getArchivedTasks(repositoryId, cursor);
}

export function loadTrashedTasks(repositoryId?: string, cursor?: string): Promise<TaskPage> {
  return requireClient().getTrashedTasks(repositoryId, cursor);
}

function withChecklistItem(task: TaskContract, index: number, checked: boolean): TaskContract {
  const description = setChecklistItem(task.description, index, checked);
  return { ...task, description, checklist: countChecklist(description) };
}

export async function checkTaskItem(taskId: string, index: number, checked: boolean): Promise<void> {
  const before = tasksStore.get().byId[taskId];
  if (!before) {
    return;
  }

  const release = holdOptimisticEdit(before);
  storeTask(withChecklistItem(before, index, checked), true);
  try {
    storeTask(await requireClient().checkTaskItem(taskId, { index, checked }));
  } catch (error) {
    toast.error(taskProblem(error, t("tasks.toast.unknown")));
    try {
      storeTask(await requireClient().getTask(taskId), true);
    } catch {
      const current = tasksStore.get().byId[taskId];
      if (current) {
        storeTask(withChecklistItem(current, index, !checked), true);
      }
    }
  } finally {
    release();
  }
}

export async function linkLane(taskId: string, laneId: string): Promise<void> {
  storeTask(await requireClient().linkTaskLane(taskId, laneId));
}

export async function unlinkLane(taskId: string, laneId: string): Promise<void> {
  const result = await requireClient().unlinkTaskLane(taskId, laneId);
  if (result) {
    storeTask(result);
    return;
  }

  const task = tasksStore.get().byId[taskId];
  if (task) {
    storeTask({ ...task, laneIds: task.laneIds.filter((candidate) => candidate !== laneId) }, true);
  }
}

export async function startTaskLane(taskId: string, request: StartTaskLaneRequest): Promise<StartTaskLaneResponse> {
  const response = await requireClient().startTaskLane(taskId, request);
  for (const task of response.tasks ?? [response.task]) {
    storeTask(task);
  }
  return response;
}

export async function purgeTask(taskId: string): Promise<void> {
  await requireClient().purgeTask(taskId);
  removeTask(taskId);
}

export function emptyTaskTrash(repositoryId?: string): Promise<void> {
  return requireClient().emptyTaskTrash(repositoryId);
}

export async function linkIssue(taskId: string, number: number): Promise<TaskContract> {
  const task = await requireClient().linkTaskIssue(taskId, number);
  storeTask(task);
  return task;
}

export async function refreshFromIssue(taskId: string): Promise<TaskContract | null> {
  return withRevision(taskId, (task) => requireClient().refreshTaskFromIssue(taskId, task.revision));
}

export async function loadLabels(repositoryId: string): Promise<TaskLabel[]> {
  const labels = await requireClient().getRepositoryLabels(repositoryId);
  labelsStore.set((current) => ({ ...current, [repositoryId]: labels }));
  return labels;
}

export async function createLabel(repositoryId: string, name: string, color: string): Promise<TaskLabel> {
  const label = await requireClient().createRepositoryLabel(repositoryId, { name, color });
  labelsStore.set((current) => ({ ...current, [repositoryId]: [...(current[repositoryId] ?? []).filter((candidate) => candidate.id !== label.id), label] }));
  return label;
}

function patchTaskLabels(change: (label: TaskLabel) => TaskLabel | null): void {
  tasksStore.set((state) => {
    const byId: Record<string, TaskContract> = {};
    for (const [id, current] of Object.entries(state.byId)) {
      const labels = current.labels.map(change).filter((label): label is TaskLabel => label !== null);
      byId[id] = labels.length === current.labels.length && labels.every((label, at) => label === current.labels[at]) ? current : { ...current, labels };
    }
    return { ...state, byId };
  });
}

export async function updateLabel(repositoryId: string, labelId: string, changes: UpdateLabelRequest): Promise<TaskLabel> {
  const label = await requireClient().updateLabel(labelId, changes);
  labelsStore.set((current) => ({ ...current, [repositoryId]: (current[repositoryId] ?? []).map((candidate) => (candidate.id === label.id ? label : candidate)) }));
  patchTaskLabels((candidate) => (candidate.id === label.id ? label : candidate));
  return label;
}

export async function deleteLabel(repositoryId: string, labelId: string): Promise<void> {
  await requireClient().deleteLabel(labelId);
  labelsStore.set((current) => ({ ...current, [repositoryId]: (current[repositoryId] ?? []).filter((candidate) => candidate.id !== labelId) }));
  patchTaskLabels((candidate) => (candidate.id === labelId ? null : candidate));
}

function storeRepository(repository: Repository): void {
  repositoriesStore.set((current) => current.map((candidate) => (candidate.id === repository.id ? { ...candidate, ...repository } : candidate)));
}

export function taskPrefixesOf(repository: Repository | undefined): string[] {
  if (!repository) {
    return [];
  }

  return repository.taskPrefixes ?? (repository.taskPrefix ? [repository.taskPrefix] : []);
}

export function loadTaskPrefixes(repositoryId: string): Promise<RepositoryTaskPrefix[]> {
  return requireClient().getTaskPrefixes(repositoryId);
}

export async function addTaskPrefix(repositoryId: string, prefix: string): Promise<void> {
  storeRepository(await requireClient().addTaskPrefix(repositoryId, prefix));
}

export async function makeDefaultTaskPrefix(repositoryId: string, prefix: string): Promise<void> {
  storeRepository(await requireClient().makeDefaultTaskPrefix(repositoryId, prefix));
}

export async function removeTaskPrefix(repositoryId: string, prefix: string): Promise<void> {
  storeRepository(await requireClient().removeTaskPrefix(repositoryId, prefix));
  if (tasksStore.get().loaded) {
    void loadTasks();
  }
}

export const issueRepositoriesStore = createStore<ReadonlySet<string> | null>(null);

let pendingIssueRepositories: Promise<void> | null = null;

export function loadIssueRepositories(): Promise<void> {
  pendingIssueRepositories ??= requireClient()
    .getIssueRepositories()
    .then(
      (ids) => issueRepositoriesStore.set(new Set(ids)),
      () => undefined
    )
    .finally(() => {
      pendingIssueRepositories = null;
    });
  return pendingIssueRepositories;
}

export function useIssueRepositories(): ReadonlySet<string> | null {
  const known = useStore(issueRepositoriesStore);
  const connected = useStore(hostStore).kind === "connected";

  useEffect(() => {
    if (connected && issueRepositoriesStore.get() === null) {
      void loadIssueRepositories();
    }
  }, [connected, known === null]);

  return known;
}

export function loadIssues(repositoryId: string): Promise<GitHubIssue[]> {
  return requireClient().getRepositoryIssues(repositoryId);
}

export async function importIssues(repositoryId: string, numbers: number[]): Promise<TaskContract[]> {
  const tasks = await requireClient().importRepositoryIssues(repositoryId, numbers);
  tasks.forEach((task) => storeTask(task));
  return tasks;
}
