import type { AgentSession } from "../../api/types/agents";

export function hasUnreadResponse(session: AgentSession): boolean {
  const last = session.lastResponseSequence ?? null;
  return last !== null && last > (session.reviewedSequence ?? 0);
}

export function unreadResponses(agents: Record<string, AgentSession>): AgentSession[] {
  return Object.values(agents)
    .filter((session) => !session.archivedAt && hasUnreadResponse(session))
    .sort((left, right) => left.updatedAt.localeCompare(right.updatedAt) || left.id.localeCompare(right.id));
}

export function isNewUnreadResponse(previous: AgentSession | undefined, next: AgentSession): boolean {
  return previous !== undefined
    && hasUnreadResponse(next)
    && (next.lastResponseSequence ?? 0) > (previous.lastResponseSequence ?? 0);
}
