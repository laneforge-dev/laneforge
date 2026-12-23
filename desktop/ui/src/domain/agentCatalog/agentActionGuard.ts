import type { AgentCatalogEntry } from "../../api/types/agentCatalog";
import { t } from "@/i18n";
import { agentEntry, useAgentCatalog, type AgentCatalogState } from "./agentCatalogStore";

export function agentBlockReason(agent: AgentCatalogEntry | undefined): string | null {
  return agent?.readiness.state === "NotReady" ? agent.readiness.message.text : null;
}

function agentBlockReasonFor(agentId: string, state?: AgentCatalogState): string | null {
  return agentBlockReason(agentEntry(agentId, state));
}

export function missingAgentReason({ catalog, loading, error }: AgentCatalogState): string {
  if (!loading && error) {
    return t("repositories.startBox.agentsFailed", { error });
  }

  return !loading && catalog ? t("repositories.startBox.noAgents") : t("settings.agents.checking");
}

export function useAgentBlockReason(agentId: string | null | undefined): string | null {
  const state = useAgentCatalog();
  return agentId ? agentBlockReasonFor(agentId, state) : null;
}
