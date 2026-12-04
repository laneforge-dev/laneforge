import type { AgentSession } from "../../api/types/agents";

export function canToggleSessionArchive(session: AgentSession): boolean {
  const running = session.status === "Running" || session.status === "Starting";
  return Boolean(session.archivedAt) || !(session.kind === "Managed" && (running || session.isLive));
}
