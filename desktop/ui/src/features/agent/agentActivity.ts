import type { AgentEvent, AgentSession } from "../../api/types/agents";
import { toolSummary } from "./timeline/tools/normalizeTool";

export function isWorking(session: AgentSession): boolean {
  return session.status === "Running" || session.status === "Starting";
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

export function currentActivity(events: AgentEvent[]): string {
  const last = events.at(-1);
  switch (last?.kind) {
    case "ToolUse": {
      if (!last.toolName) {
        return "Using a tool";
      }

      const { label, target } = toolSummary(last.toolName, last.toolInput ?? last.text);
      return target ? `${label} ${target}` : label;
    }
    case "ToolResult":
      return "Reading the result";
    case "Thinking":
      return "Thinking";
    case "Text":
      return "Writing a reply";
    case "Retry":
      return last.text ?? "Retrying the API call";
    default:
      return "Starting";
  }
}

export function usageTotals(events: AgentEvent[]): { input: number; output: number } {
  return events.reduce(
    (totals, event) => ({
      input: totals.input + (event.inputTokens ?? 0),
      output: totals.output + (event.outputTokens ?? 0)
    }),
    { input: 0, output: 0 }
  );
}
