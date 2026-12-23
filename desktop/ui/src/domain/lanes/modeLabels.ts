import type { AgentMode } from "../../api/types/agents";
import { t, type MessageKey } from "@/i18n";

export const agentModes: AgentMode[] = ["default", "acceptEdits", "plan"];

export function isAgentMode(value: string | null): value is AgentMode {
  return value !== null && agentModes.includes(value as AgentMode);
}

export function modeLabel(mode: string | null): string {
  return isAgentMode(mode) ? agentModeLabel(mode) : (mode ?? t("agent.mode.unknown"));
}

const modeCopy: Record<AgentMode, { label: MessageKey; hint: MessageKey }> = {
  default: { label: "agent.mode.default.label", hint: "agent.mode.default.hint" },
  acceptEdits: { label: "agent.mode.acceptEdits.label", hint: "agent.mode.acceptEdits.hint" },
  plan: { label: "agent.mode.plan.label", hint: "agent.mode.plan.hint" }
};

export function agentModeLabel(mode: AgentMode): string {
  return t(modeCopy[mode].label);
}

const agentModeHints: Record<string, Record<AgentMode, MessageKey>> = {
  "claude-code": {
    default: "agent.mode.default.claudeHint",
    acceptEdits: "agent.mode.acceptEdits.claudeHint",
    plan: "agent.mode.plan.claudeHint"
  },
  codex: {
    default: "agent.mode.default.codexHint",
    acceptEdits: "agent.mode.acceptEdits.codexHint",
    plan: "agent.mode.plan.codexHint"
  }
};

export function agentModeHint(mode: AgentMode, agentId?: string | null): string {
  const specific = agentId ? agentModeHints[agentId]?.[mode] : undefined;
  return t(specific ?? modeCopy[mode].hint);
}
