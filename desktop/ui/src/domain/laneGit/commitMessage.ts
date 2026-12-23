import type { TaskContract } from "../../api/types/tasks";
import { taskKey } from "../tasks/taskLabels";

interface CommitMessageSources {
  repositoryId: string;
  laneIds: readonly string[];
  tasks: readonly TaskContract[];
  fallback: string;
}

function linkedTaskLines({ repositoryId, laneIds, tasks }: CommitMessageSources): string[] {
  return tasks
    .filter((task) => task.repositoryId === repositoryId && !task.deletedAt && task.laneIds.some((laneId) => laneIds.includes(laneId)))
    .sort((left, right) => left.number - right.number)
    .map((task) => `${taskKey(task)} ${task.title.trim()}`);
}

export function defaultCommitMessage(sources: CommitMessageSources): string {
  const tasks = linkedTaskLines(sources);
  if (tasks.length > 0) {
    return tasks.join("\n");
  }

  return sources.fallback;
}
