import { dateTimeFormat, t } from "@/i18n";
import type { AgentSession } from "../../api/types/agents";

const startedOptions: Intl.DateTimeFormatOptions = { day: "numeric", month: "short", hour: "2-digit", minute: "2-digit" };

export function runLabel(run: AgentSession, number: number, agentName: string): string {
  const started = dateTimeFormat(startedOptions).format(new Date(run.createdAt));
  return [t("agent.timeline.run", { number }), agentName, started, run.title].filter(Boolean).join(" · ");
}
