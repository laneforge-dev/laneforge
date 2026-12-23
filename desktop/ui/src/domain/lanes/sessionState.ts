import type { AgentSession } from "../../api/types/agents";
import type { PendingInput } from "../../api/types/pendingInputs";
import { t } from "@/i18n";
import { laneStatusLabel, laneTone, runStatus } from "./laneModel";

export type SessionTone = "waiting" | "live" | "idle" | "observed" | "failed";

interface SessionState {
  tone: SessionTone;
  label: string;
  pending: PendingInput | null;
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
  if (session.archivedAt && !pending) {
    return { tone: "idle", label: t("home.status.archived"), pending: null };
  }

  const status = runStatus(session, Boolean(pending));
  const observed = session.kind === "Observed" && (status === "running" || status === "idle");
  return { tone: observed ? "observed" : laneTone(status), label: laneStatusLabel(status), pending: pending ?? null };
}
