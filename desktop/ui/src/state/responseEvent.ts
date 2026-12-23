import type { AgentEvent } from "../api/types/agents";
import { agentEventsStore, requireClient } from "./stores";

export async function loadResponseEvent(sessionId: string, sequence: number | null): Promise<AgentEvent | null> {
  if (sequence === null) {
    return null;
  }

  const cached = agentEventsStore.get()[sessionId]?.find((event) => event.sequence === sequence);
  if (cached) {
    return cached;
  }

  const [event] = await requireClient().getAgentEvents(sessionId, sequence - 1, 1);
  return event?.sequence === sequence ? event : null;
}
