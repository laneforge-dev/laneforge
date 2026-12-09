import type { AgentEvent } from "../../../api/types/agents";
import type { TimelineItem } from "./buildTimeline";

export function itemKeyForSequence(items: TimelineItem[], events: AgentEvent[], sequence: number): string | null {
  const key = String(sequence);
  if (items.some((item) => item.key === key)) {
    return key;
  }

  const source = events.find((candidate) => candidate.sequence === sequence);
  if (!source) {
    return null;
  }

  if (source.kind === "ToolResult" && source.toolUseId) {
    const use = events.find((candidate) => candidate.kind === "ToolUse" && candidate.toolUseId === source.toolUseId);
    if (use && items.some((item) => item.key === String(use.sequence))) {
      return String(use.sequence);
    }
  }

  const before = items.filter((item) => Number(item.key) <= sequence);
  return before.at(-1)?.key ?? null;
}
