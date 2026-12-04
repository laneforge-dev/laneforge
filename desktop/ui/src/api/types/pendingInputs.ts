import type { AgentMode } from "./agents";

export type PendingInputKind = "Approval" | "Question" | "Plan" | "Elicitation" | "Idle";
export type PendingInputSource = "Managed" | "Hook";
export type PendingInputStatus = "Open" | "Answered" | "AnsweredElsewhere" | "Cancelled" | "Dismissed" | "Expired" | "SessionEnded";

export type PendingInputDecision = "Allow" | "AllowForSession" | "Deny";
export type PendingInputState = "open" | "resolved";

export interface PendingInputQuery {
  state?: PendingInputState;
  limit?: number;
}

export interface PendingInputOption {
  label: string;
  description: string | null;
}

export interface PendingInputQuestion {
  question: string;
  header: string | null;
  multiSelect: boolean;
  options: PendingInputOption[];
}

export interface PendingInput {
  id: string;
  sessionId: string;
  kind: PendingInputKind;
  source: PendingInputSource;
  status: PendingInputStatus;
  title: string;
  detail: string | null;
  reason: string | null;
  toolName: string | null;
  toolUseId: string | null;
  toolInput: string | null;
  questions: PendingInputQuestion[];
  canAllowForSession: boolean;
  isSubagent: boolean;
  createdAt: string;
  resolvedAt: string | null;
  decision: PendingInputDecision | null;
}

export interface AnswerPendingInputRequest {
  decision: PendingInputDecision;
  message?: string;
  answers?: Record<string, string>;
  planMode?: AgentMode;
}
