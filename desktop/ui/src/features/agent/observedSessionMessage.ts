import type { AgentCatalogEntry } from "../../api/types/agentCatalog";
import type { AgentSession } from "../../api/types/agents";

export interface ObservedSessionMessage {
  text: string;
  offerFix: boolean;
}

export function observedSessionMessage(session: AgentSession, agent: AgentCatalogEntry | undefined): ObservedSessionMessage {
  const name = agent?.displayName ?? session.agentId;
  if (session.status !== "Running") {
    return { text: "Session ended in the terminal.", offerFix: false };
  }

  switch (agent?.hooks.status) {
    case "NotInstalled":
      return { text: `Not connected. The Laneforge plugin for ${name} is not installed.`, offerFix: true };
    case "Outdated":
      return { text: `Not connected. The Laneforge plugin for ${name} needs to be reinstalled.`, offerFix: true };
    case "Untrusted":
      return { text: `Not connected. The Laneforge plugin hooks for ${name} are not trusted.`, offerFix: true };
    default:
      return { text: `Not connected. Laneforge connects when ${name} next calls the plugin.`, offerFix: false };
  }
}
