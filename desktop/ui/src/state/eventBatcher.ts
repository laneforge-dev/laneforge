import type { AgentEvent } from "../api/types/agents";
import { mergeEvents } from "./mergeEvents";
import { agentEventsStore } from "./stores";

export const eventBatchMs = 50;

const queued = new Map<string, AgentEvent[]>();
let timer: ReturnType<typeof setTimeout> | null = null;

export function queueAgentEvent(sessionId: string, event: AgentEvent): void {
  const events = queued.get(sessionId);
  if (events) {
    events.push(event);
  } else {
    queued.set(sessionId, [event]);
  }

  if (timer === null) {
    timer = setTimeout(flushAgentEvents, eventBatchMs);
  }
}

export function flushAgentEvents(): void {
  if (timer !== null) {
    clearTimeout(timer);
    timer = null;
  }

  if (queued.size === 0) {
    return;
  }

  const batches = [...queued];
  queued.clear();
  agentEventsStore.set((current) => {
    let next = current;
    for (const [sessionId, events] of batches) {
      if (current[sessionId]) {
        if (next === current) {
          next = { ...current };
        }

        next[sessionId] = mergeEvents(next[sessionId], events);
      }
    }

    return next;
  });
}

export function discardQueuedAgentEvents(sessionId: string): void {
  queued.delete(sessionId);
}
