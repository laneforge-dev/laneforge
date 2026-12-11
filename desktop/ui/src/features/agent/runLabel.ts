import type { AgentSession } from "../../api/types/agents";
import { vendorLabel } from "../../lib/format";

export function runLabel(run: AgentSession, number: number): string {
  const started = new Date(run.createdAt).toLocaleString("en-GB", { day: "numeric", month: "short", hour: "2-digit", minute: "2-digit" });
  return [`Run ${number}`, vendorLabel(run.vendor), started, run.title].filter(Boolean).join(" · ");
}
