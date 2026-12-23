import { t } from "@/i18n";
import type { AgentEvent, AgentSession } from "../../api/types/agents";
import { resumeFailedCode } from "../../domain/timeline/buildTimeline";
import { toolSummary } from "../../domain/timeline/tools/normalizeTool";

const startFailedCode = "Agent.StartFailed";

export function needsNewSession(session: AgentSession, events: AgentEvent[]): boolean {
  if (session.kind !== "Managed" || session.status !== "Failed") {
    return false;
  }

  for (let index = events.length - 1; index >= 0; index--) {
    const event = events[index];
    if (event.kind === "Error") {
      return event.errorCode === resumeFailedCode || (event.errorCode === startFailedCode && event.values?.reason === "rejected" && session.externalSessionId !== null);
    }
    if (event.kind === "Prompt" || event.kind === "Cleared") {
      return false;
    }
  }

  return false;
}

export function lastPrompt(events: AgentEvent[]): string | null {
  for (let index = events.length - 1; index >= 0; index--) {
    if (events[index].kind === "Prompt" && events[index].text) {
      return events[index].text;
    }
  }

  return null;
}

export function turnStartedAt(events: AgentEvent[], session: AgentSession): string {
  for (let index = events.length - 1; index >= 0; index--) {
    const event = events[index];
    if (event.kind === "Prompt" || (event.kind === "Status" && event.status === "Running")) {
      return event.createdAt;
    }
  }

  return session.updatedAt;
}

export function isReplyStopped(events: AgentEvent[]): boolean {
  for (let index = events.length - 1; index >= 0; index--) {
    const event = events[index];
    if (event.kind === "Interrupted") {
      return true;
    }
    if (event.kind === "Prompt" || (event.kind === "Status" && (event.status === "Running" || event.status === "Starting"))) {
      return false;
    }
  }

  return false;
}

export function currentActivity(events: AgentEvent[]): string {
  const last = events.at(-1);
  switch (last?.kind) {
    case "ToolUse": {
      if (!last.toolName) {
        return t("agent.activity.tool");
      }

      const { label, target } = toolSummary(last.toolName, last.toolInput ?? last.text);
      return target ? `${label} ${target}` : label;
    }
    case "ToolResult":
      return t("agent.activity.result");
    case "Thinking":
      return t("agent.activity.thinking");
    case "Text":
      return t("agent.activity.writing");
    case "Retry":
      return retryActivity(last);
    default:
      return t("agent.activity.starting");
  }
}

function retryActivity(event: AgentEvent): string {
  const { attempt, maxAttempts, status } = event.values ?? {};
  if (!attempt || !maxAttempts) {
    return event.text ?? t("agent.activity.retrying");
  }

  const reason = event.text ?? (status ? t("agent.activity.retryStatus", { status }) : t("agent.activity.retryNoResponse"));
  return t("agent.activity.retryingAttempt", { attempt, max: maxAttempts, reason });
}

export function observedModel(events: AgentEvent[]): string | null {
  for (let index = events.length - 1; index >= 0; index--) {
    const model = events[index].usage?.model;
    if (model) {
      return model;
    }
  }

  return null;
}

export function usageTotals(events: AgentEvent[]): { input: number; output: number } {
  return events.reduce(
    (totals, event) => ({
      input: totals.input + (event.usage ? event.usage.inputTokens + event.usage.cachedInputTokens + event.usage.cacheWriteTokens : (event.inputTokens ?? 0)),
      output: totals.output + (event.usage?.outputTokens ?? event.outputTokens ?? 0)
    }),
    { input: 0, output: 0 }
  );
}
