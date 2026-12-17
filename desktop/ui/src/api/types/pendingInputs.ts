import type { AgentMode } from "./agents";

export type PendingInputKind = "Approval" | "Question" | "Plan" | "Elicitation";
export type PendingInputSource = "Managed" | "Hook";
export type PendingInputStatus = "Open" | "Answered" | "AnsweredElsewhere" | "Cancelled" | "Dismissed" | "Expired" | "SessionEnded";

export type PendingInputDecision = "Allow" | "AllowForSession" | "Deny";
export type PendingInputState = "open" | "resolved";

export type PendingInputAction =
  | "UseTool"
  | "RunCommand"
  | "EditFile"
  | "WriteFile"
  | "ApplyFileChanges"
  | "FetchPage"
  | "SearchWeb"
  | "AnswerQuestions"
  | "ReviewPlan"
  | "ProvideServerInput";

export interface PendingInputQuery {
  state?: PendingInputState;
  laneId?: string;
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
  laneId: string;
  kind: PendingInputKind;
  source: PendingInputSource;
  status: PendingInputStatus;
  action: PendingInputAction;
  title: string;
  detail: string | null;
  reason: string | null;
  workingDirectory: string | null;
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

export interface PendingInputResolution {
  kind: PendingInputKind;
  action: PendingInputAction;
  toolName: string | null;
  subject: string | null;
  decision: PendingInputDecision | null;
  message: string | null;
  planMode: string | null;
  answers: Record<string, string> | null;
}

export interface PendingInputUpdated {
  laneId: string;
  input: PendingInput;
}
