import type { AgentMode } from "../../api/types/agents";

export const modeLabels: Record<AgentMode, string> = {
  acceptEdits: "Edit files in its lane",
  plan: "Plan only, no edits",
  default: "Ask before acting"
};

export const agentModes = Object.keys(modeLabels) as AgentMode[];

export function isAgentMode(value: string | null): value is AgentMode {
  return value !== null && agentModes.includes(value as AgentMode);
}

export function modeLabel(mode: string | null): string {
  return isAgentMode(mode) ? modeLabels[mode] : (mode ?? "unknown");
}
