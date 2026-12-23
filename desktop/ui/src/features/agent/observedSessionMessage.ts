import { t } from "@/i18n";
import type { AgentCatalogEntry } from "../../api/types/agentCatalog";
import type { AgentSession } from "../../api/types/agents";
import { agentLabel } from "../../domain/agentCatalog/agentCatalogStore";

interface ObservedSessionMessage {
  text: string;
  offerFix: boolean;
}

export function observedSessionMessage(session: AgentSession, agent: AgentCatalogEntry | undefined): ObservedSessionMessage {
  const name = agent?.displayName ?? agentLabel(session.agentId);
  if (session.status !== "Running") {
    return { text: t("agent.observed.ended"), offerFix: false };
  }

  switch (agent?.hooks.status) {
    case "NotInstalled":
      return { text: t("agent.observed.notInstalled", { agent: name }), offerFix: true };
    case "Outdated":
      return { text: t("agent.observed.outdated", { agent: name }), offerFix: true };
    case "Untrusted":
      return { text: t("agent.observed.untrusted", { agent: name }), offerFix: true };
    default:
      return { text: t("agent.observed.waiting", { agent: name }), offerFix: false };
  }
}
