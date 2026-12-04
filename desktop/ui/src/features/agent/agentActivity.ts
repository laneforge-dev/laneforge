import type { AgentEvent, AgentSession } from "../../api/types/agents";

const pathKeys = ["file_path", "path", "pattern", "command", "url"];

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

function toolTarget(input: string | null): string | null {
  if (!input) {
    return null;
  }

  try {
    const parsed = JSON.parse(input) as Record<string, unknown>;
    const value = pathKeys.map((key) => parsed[key]).find((candidate) => typeof candidate === "string");
    return typeof value === "string" ? value.split("\n")[0] : null;
  } catch {
    return null;
  }
}

export function currentActivity(events: AgentEvent[]): string {
  const last = events.at(-1);
  switch (last?.kind) {
    case "ToolUse": {
      const target = toolTarget(last.toolInput);
      return target ? `${last.toolName ?? "Tool"} ${target}` : (last.toolName ?? "Using a tool");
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
