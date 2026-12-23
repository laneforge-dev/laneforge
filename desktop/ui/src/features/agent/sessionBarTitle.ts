import { t } from "@/i18n";
import type { AgentEvent, AgentSession } from "../../api/types/agents";
import type { TaskContract } from "../../api/types/tasks";
import { taskKey } from "../../domain/tasks/taskLabels";

const promptTitleLength = 60;

export function eventsSinceClear(events: readonly AgentEvent[]): readonly AgentEvent[] {
  for (let index = events.length - 1; index >= 0; index--) {
    if (events[index].kind === "Cleared") {
      return events.slice(index + 1);
    }
  }

  return events;
}

function cutTitle(title: string, events: readonly AgentEvent[]): string {
  const prompt = events.find((event) => event.kind === "Prompt")?.text?.trim();
  return prompt && prompt.length > title.length && prompt.startsWith(title) ? `${title}…` : title;
}

function promptTitle(events: readonly AgentEvent[]): string {
  const prompt = events.find((event) => event.kind === "Prompt")?.text?.trim().split("\n")[0]?.trim();
  if (!prompt) {
    return t("agent.view.newSession");
  }

  return prompt.length > promptTitleLength ? `${prompt.slice(0, promptTitleLength).trimEnd()}…` : prompt;
}

export function sessionBarTitle(session: AgentSession, tasks: readonly TaskContract[], events: readonly AgentEvent[]): string | null {
  const linked = tasks
    .filter((task) => !task.deletedAt && task.laneIds.includes(session.laneId))
    .sort((left, right) => left.number - right.number)
    .map((task) => `${taskKey(task)} ${task.title.trim()}`);
  if (linked.length > 0) {
    return linked.join(" · ");
  }

  const current = eventsSinceClear(events);
  if (current.length < events.length) {
    return promptTitle(current);
  }

  const title = session.title?.trim();
  return title ? cutTitle(title, events) : null;
}
