import type { TaskContract, TaskPriority, TaskStatus } from "../../api/types/tasks";
import { t, type MessageKey } from "@/i18n";

const statusKeys: Record<TaskStatus, MessageKey> = {
  backlog: "tasks.status.backlog",
  todo: "tasks.status.todo",
  "in-progress": "tasks.status.inProgress",
  review: "tasks.status.review",
  done: "tasks.status.done",
  cancelled: "tasks.status.cancelled"
};

const priorityKeys: Record<TaskPriority, MessageKey> = {
  none: "tasks.priority.none",
  urgent: "tasks.priority.urgent",
  high: "tasks.priority.high",
  medium: "tasks.priority.medium",
  low: "tasks.priority.low"
};

export function taskStatusLabel(status: TaskStatus): string {
  return t(statusKeys[status]);
}

export function taskPriorityLabel(priority: TaskPriority): string {
  return t(priorityKeys[priority]);
}

export function taskKey(task: Pick<TaskContract, "key" | "number">): string {
  return task.key ?? `#${task.number}`;
}

export const labelColors = ["#8b8d98", "#5b8def", "#3fa37a", "#9b7be0", "#2a9db0", "#c0569a", "#b8a03a"];
