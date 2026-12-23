import type { TaskContract, TaskPriority } from "../../api/types/tasks";
import { taskKey } from "./taskLabels";

export interface TaskFilter {
  repositoryId: string | null;
  labels: string[];
  priorities: TaskPriority[];
  search: string;
  onlyNeedsYou: boolean;
}

export const emptyTaskFilter: TaskFilter = { repositoryId: null, labels: [], priorities: [], search: "", onlyNeedsYou: false };

function matchesTask(task: TaskContract, filter: TaskFilter): boolean {
  if (filter.repositoryId && task.repositoryId !== filter.repositoryId) {
    return false;
  }

  if (filter.onlyNeedsYou && !task.needsYou) {
    return false;
  }

  if (filter.priorities.length > 0 && !filter.priorities.includes(task.priority)) {
    return false;
  }

  if (filter.labels.length > 0 && !task.labels.some((label) => filter.labels.includes(label.name))) {
    return false;
  }

  const needle = filter.search.trim().toLowerCase();
  if (!needle) {
    return true;
  }

  return task.title.toLowerCase().includes(needle) || taskKey(task).toLowerCase().includes(needle) || task.description.toLowerCase().includes(needle);
}

export function filterTasks(tasks: TaskContract[], filter: TaskFilter): TaskContract[] {
  return tasks.filter((task) => matchesTask(task, filter));
}

export function isFiltered(filter: TaskFilter): boolean {
  return filter.labels.length > 0 || filter.priorities.length > 0 || filter.search.trim() !== "" || filter.onlyNeedsYou;
}

export function activeTaskFilterCount(filter: TaskFilter, repositoryIsFilter: boolean): number {
  return (repositoryIsFilter && filter.repositoryId ? 1 : 0) + filter.labels.length + filter.priorities.length +(filter.onlyNeedsYou ? 1 : 0);
}

export function clearTaskFilters(filter: TaskFilter, repositoryIsFilter: boolean): TaskFilter {
  return { ...emptyTaskFilter, repositoryId: repositoryIsFilter ? null : filter.repositoryId, search: filter.search };
}

export function labelNames(tasks: TaskContract[]): string[] {
  return [...new Set(tasks.flatMap((task) => task.labels.map((label) => label.name)))].sort((left, right) => left.localeCompare(right));
}

export function labelColor(tasks: TaskContract[], name: string): string | undefined {
  return tasks.flatMap((task) => task.labels).find((label) => label.name === name)?.color;
}
