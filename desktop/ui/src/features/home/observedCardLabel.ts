import { t } from "@/i18n";
import type { AgentSession } from "../../api/types/agents";

export function observedCardLabel(session: AgentSession): string {
  if (session.isConnected) {
    return t("cockpit.observed.connected");
  }

  return t(session.status === "Running" ? "cockpit.observed.notConnected" : "cockpit.observed.ended");
}
