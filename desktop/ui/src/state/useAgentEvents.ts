import { useCallback, useEffect } from "react";
import type { AgentEvent } from "../api/types/agents";
import { watchAgentEvents } from "./agentEventWatchers";
import { useStoreSelector } from "./createStore";
import { agentEventsStore, agentHistoryStore } from "./stores";

const noEvents: AgentEvent[] = [];

export function useAgentEvents(sessionId: string | undefined): AgentEvent[] {
  useEffect(() => (sessionId ? watchAgentEvents(sessionId) : undefined), [sessionId]);
  const select = useCallback((events: Record<string, AgentEvent[]>) => (sessionId ? events[sessionId] : undefined) ?? noEvents, [sessionId]);
  return useStoreSelector(agentEventsStore, select);
}

export function useAgentHistory(sessionId: string | undefined): { hasOlder: boolean } | undefined {
  const select = useCallback((history: Record<string, { hasOlder: boolean }>) => (sessionId ? history[sessionId] : undefined), [sessionId]);
  return useStoreSelector(agentHistoryStore, select);
}
