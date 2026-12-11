import type { AgentSession } from "../../api/types/agents";
import type { PendingInput } from "../../api/types/pendingInputs";
import { hasUnreadResponse } from "../pendingInputs/unreadResponses";

export type SessionTone = "waiting" | "live" | "idle" | "observed" | "failed";

export interface SessionState {
  tone: SessionTone;
  label: string;
  pending: PendingInput | null;
}

export function waitingLabel(input: PendingInput): string {
  switch (input.kind) {
    case "Approval":
      return "Waiting for approval";
    case "Plan":
      return "Waiting for plan review";
    default:
      return "Waiting for decision";
  }
}

export function pendingBySession(inputs: PendingInput[]): Map<string, PendingInput> {
  const bySession = new Map<string, PendingInput>();
  for (const input of inputs) {
    const current = bySession.get(input.sessionId);
    if (!current || input.createdAt < current.createdAt) {
      bySession.set(input.sessionId, input);
    }
  }
  return bySession;
}

export function sessionState(session: AgentSession, pending: PendingInput | undefined | null): SessionState {
  if (pending) {
    return { tone: "waiting", label: waitingLabel(pending), pending };
  }

  if (session.archivedAt) {
    return { tone: "idle", label: "Archived", pending: null };
  }

  const observed = session.kind === "Observed";
  switch (session.status) {
    case "Starting":
      return { tone: "live", label: "Starting", pending: null };
    case "Running":
      return observed
        ? { tone: "observed", label: "Running in your terminal", pending: null }
        : { tone: "live", label: "Working", pending: null };
    case "Failed":
      return { tone: "failed", label: "Failed", pending: null };
    case "Stopped":
      return { tone: "idle", label: "Stopped", pending: null };
    case "Resumable":
      return { tone: "idle", label: hasUnreadResponse(session) ? "Response ready" : "Ready to continue", pending: null };
    default:
      if (hasUnreadResponse(session)) {
        return { tone: observed ? "observed" : "idle", label: "Response ready", pending: null };
      }

      return { tone: observed ? "observed" : "idle", label: observed ? "Idle in your terminal" : "Ready for review", pending: null };
  }
}
