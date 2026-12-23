import type { AgentEvent } from "../../../api/types/agents";
import type { TimelineItem } from "../../../domain/timeline/buildTimeline";

export function newestItemKey(items: TimelineItem[]): string | undefined {
  return items.reduce<TimelineItem | undefined>((newest, item) => (newest && Number(newest.key) >= Number(item.key) ? newest : item), undefined)?.key;
}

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

  return newestItemKey(items.filter((item) => Number(item.key) <= sequence)) ?? null;
}
