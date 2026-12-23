import type { TaskContract, TaskStatus } from "../../api/types/tasks";
import { isValidLaneName, shortenLaneName } from "../lanes/laneName";
import { taskKey } from "./taskLabels";

const closedStatuses: ReadonlySet<TaskStatus> = new Set(["done", "cancelled"]);

function isOpenTask(task: Pick<TaskContract, "status">): boolean {
  return !closedStatuses.has(task.status);
}

function matches(task: TaskContract, needle: string): boolean {
  return task.title.toLowerCase().includes(needle) || taskKey(task).toLowerCase().includes(needle);
}

function byPickOrder(left: TaskContract, right: TaskContract): number {
  const open = Number(isOpenTask(right)) - Number(isOpenTask(left));
  if (open !== 0) {
    return open;
  }

  const laneless = Number(left.laneIds.length > 0) - Number(right.laneIds.length > 0);
  if (laneless !== 0) {
    return laneless;
  }

  return right.updatedAt.localeCompare(left.updatedAt) || right.number - left.number;
}

export function pickableTasks(tasks: Iterable<TaskContract>, repositoryId: string, query: string): TaskContract[] {
  const needle = query.trim().toLowerCase();
  const result: TaskContract[] = [];
  for (const task of tasks) {
    if (task.repositoryId !== repositoryId) {
      continue;
    }

    if (needle === "" ? isOpenTask(task) : matches(task, needle)) {
      result.push(task);
    }
  }
  return result.sort(byPickOrder);
}

export function withSelectedFirst(tasks: readonly TaskContract[], selected: readonly TaskContract[]): TaskContract[] {
  const listed = new Set(tasks.map((task) => task.id));
  return [...selected.filter((task) => !listed.has(task.id)), ...tasks];
}

export function taskLaneName(task: Pick<TaskContract, "key" | "number" | "title">): string {
  const name = shortenLaneName(task.title);
  return isValidLaneName(name) ? name : taskBranchKey(task);
}

export function taskBranchKey(task: Pick<TaskContract, "key" | "number">): string {
  return task.key ?? `task-${task.number}`;
}

export function followPrefill(current: string, previous: string | null, next: string): string {
  return current === "" || current === previous ? next : current;
}
