import type { AgentCatalogEntry } from "../../api/types/agentCatalog";
import { agentEntry, useAgentCatalog, type AgentCatalogState } from "./agentCatalogStore";

export function agentBlockReason(agent: AgentCatalogEntry | undefined): string | null {
  return agent?.readiness.state === "NotReady" ? agent.readiness.message.text : null;
}

export function agentBlockReasonFor(agentId: string, state?: AgentCatalogState): string | null {
  return agentBlockReason(agentEntry(agentId, state));
}

export function useAgentBlockReason(agentId: string | null | undefined): string | null {
  const state = useAgentCatalog();
  return agentId ? agentBlockReasonFor(agentId, state) : null;
}

export function isExclusiveAgent(agentId: string, state?: AgentCatalogState): boolean {
  return agentEntry(agentId, state)?.liveMode === "Exclusive";
}
