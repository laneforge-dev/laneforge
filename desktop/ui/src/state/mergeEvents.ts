import type { AgentEvent } from "../api/types/agents";

function isAppend(existing: AgentEvent[], incoming: AgentEvent[]): boolean {
  let previous = existing.length === 0 ? Number.NEGATIVE_INFINITY : existing[existing.length - 1].sequence;
  for (const event of incoming) {
    if (event.sequence <= previous) {
      return false;
    }

    previous = event.sequence;
  }

  return true;
}

export function mergeEvents(existing: AgentEvent[], incoming: AgentEvent[]): AgentEvent[] {
  if (incoming.length === 0) {
    return existing;
  }

  if (isAppend(existing, incoming)) {
    return [...existing, ...incoming];
  }

  const bySequence = new Map(existing.map((event) => [event.sequence, event]));
  incoming.forEach((event) => bySequence.set(event.sequence, event));
  return [...bySequence.values()].sort((left, right) => left.sequence - right.sequence);
}
