import type { AgentSession } from "../../api/types/agents";
import type { PluginState } from "../../api/types/plugins";
import { vendorLabel } from "../../lib/format";

export interface ObservedSessionMessage {
  text: string;
  offerFix: boolean;
}

export function observedSessionMessage(session: AgentSession, plugin: PluginState | undefined): ObservedSessionMessage {
  const name = vendorLabel(session.vendor);
  if (session.status !== "Running") {
    return { text: "Session ended in the terminal.", offerFix: false };
  }

  switch (plugin?.status) {
    case "NotInstalled":
      return { text: `Not connected. The Laneforge plugin for ${name} is not installed.`, offerFix: true };
    case "HooksUntrusted":
      return { text: `Not connected. The Laneforge plugin hooks for ${name} are not trusted.`, offerFix: true };
    default:
      return { text: `Not connected. Laneforge connects when ${name} next calls the plugin.`, offerFix: false };
  }
}
