import type { AgentSession } from "../../api/types/agents";
import { folderName, vendorLabel } from "../../lib/format";

export type KindFilter = "all" | "managed" | "observed" | "archived";

export function filterAgents(sessions: AgentSession[], kind: KindFilter, query: string): AgentSession[] {
  const needle = query.trim().toLowerCase();
  return sessions
    .filter((session) =>
      kind === "all"
        ? true
        : kind === "archived"
          ? Boolean(session.archivedAt)
          : !session.archivedAt && session.kind.toLowerCase() === kind
    )
    .filter(
      (session) =>
        needle === "" ||
        [session.title ?? "", folderName(session.cwd), session.cwd, vendorLabel(session.vendor), session.status]
          .join(" ")
          .toLowerCase()
          .includes(needle)
    )
    .sort((left, right) => rank(left) - rank(right) || right.updatedAt.localeCompare(left.updatedAt));
}

function rank(session: AgentSession): number {
  return session.status === "Running" || session.status === "Starting" ? 0 : 1;
}
