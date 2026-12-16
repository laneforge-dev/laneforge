import { agentLabel } from "../agentCatalog/agentCatalogStore";
import type { AgentSession } from "../../api/types/agents";

export function runLabel(run: AgentSession, number: number): string {
  const started = new Date(run.createdAt).toLocaleString("en-GB", { day: "numeric", month: "short", hour: "2-digit", minute: "2-digit" });
  return [`Run ${number}`, agentLabel(run.agentId), started, run.title].filter(Boolean).join(" · ");
}
