import type { AgentSession } from "../../api/types/agents";

export function observedCardLabel(session: AgentSession): string {
  if (session.isConnected) {
    return "Connected · running in your terminal";
  }

  return session.status === "Running" ? "View only · not connected" : "Ended in your terminal";
}
