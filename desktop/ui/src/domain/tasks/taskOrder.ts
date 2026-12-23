import type { TaskContract, TaskStatus } from "../../api/types/tasks";

const digits = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

export interface RankNeighbours {
  afterTaskId?: string;
  beforeTaskId?: string;
}

export function compareRank(left: string, right: string): number {
  if (left === right) {
    return 0;
  }

  return left < right ? -1 : 1;
}

export function byRank(left: TaskContract, right: TaskContract): number {
  return compareRank(left.rank, right.rank) || left.number - right.number || compareRank(left.id, right.id);
}

export function columnTasks(tasks: TaskContract[], status: TaskStatus): TaskContract[] {
  return tasks.filter((task) => task.status === status).sort(byRank);
}

export function rankNeighbours(column: TaskContract[], movedId: string, index: number): RankNeighbours {
  const others = column.filter((task) => task.id !== movedId);
  const position = Math.max(0, Math.min(index, others.length));
  const above = others[position - 1];
  const below = others[position];
  return {
    ...(above && { afterTaskId: above.id }),
    ...(below && { beforeTaskId: below.id })
  };
}

export function dropIndex(column: TaskContract[], movedId: string, beforeTaskId: string | null): number {
  const others = column.filter((task) => task.id !== movedId);
  if (beforeTaskId === null) {
    return others.length;
  }

  const index = others.findIndex((task) => task.id === beforeTaskId);
  return index < 0 ? others.length : index;
}

function midpoint(low: string, high: string | null): string {
  if (high !== null) {
    let shared = 0;
    while ((low[shared] ?? "0") === high[shared]) {
      shared += 1;
    }

    if (shared > 0) {
      return high.slice(0, shared) + midpoint(low.slice(shared), high.slice(shared));
    }
  }

  const lowDigit = low ? digits.indexOf(low[0]) : 0;
  const highDigit = high !== null ? digits.indexOf(high[0]) : digits.length;
  if (highDigit - lowDigit > 1) {
    return digits[Math.round((lowDigit + highDigit) / 2)];
  }

  if (high !== null && high.length > 1) {
    return high.slice(0, 1);
  }

  return digits[lowDigit] + midpoint(low.slice(1), null);
}

export function rankBetween(before: string | null, after: string | null): string {
  const low = before ?? "";
  if (after !== null && compareRank(low, after) >= 0) {
    return `${low}V`;
  }

  if (after !== null && /^0*$/.test(after)) {
    return "";
  }

  if ([...low, ...(after ?? "")].some((character) => !digits.includes(character))) {
    return after === null ? `${low}V` : `${low}${digits[0]}V`;
  }

  return midpoint(low, after);
}

export function placeRank(column: TaskContract[], neighbours: RankNeighbours): string {
  const above = column.find((task) => task.id === neighbours.afterTaskId);
  const below = column.find((task) => task.id === neighbours.beforeTaskId);
  return rankBetween(above?.rank ?? null, below?.rank ?? null);
}
