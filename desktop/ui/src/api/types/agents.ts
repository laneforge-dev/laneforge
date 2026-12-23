import type { AgentMediaReference } from "./media";
import type { PendingInputResolution } from "./pendingInputs";

export type AgentSessionKind = "Managed" | "Observed";

export type AgentSessionStatus = "Starting" | "Running" | "Idle" | "Stopped" | "Failed" | "Resumable";

export type AgentEventKind =
  | "Prompt"
  | "Text"
  | "Thinking"
  | "ToolUse"
  | "ToolResult"
  | "FileChange"
  | "Status"
  | "Usage"
  | "Error"
  | "Cleared"
  | "ModeChanged"
  | "Retry"
  | "InputRequested"
  | "InputCancelled"
  | "InputResolved"
  | "Interrupted";

export type CostSource = "Reported" | "Estimated";

export interface AgentUsage {
  model: string | null;
  inputTokens: number;
  cachedInputTokens: number;
  cacheWriteTokens: number;
  outputTokens: number;
  reasoningTokens: number;
  contextTokens: number | null;
  contextWindow: number | null;
  occurredAt: string | null;
  substituteModel?: string | null;
}

export type AgentMode = "acceptEdits" | "plan" | "default";

export type AgentEffort = "low" | "medium" | "high" | "max";

export type AgentRunPurpose = "UpdateFromBase" | "ResolveConflicts" | "CheckOverlaps";

export interface AgentSession {
  id: string;
  kind: AgentSessionKind;
  agentId: string;
  repositoryId: string;
  laneId: string;
  externalSessionId: string | null;
  cwd: string;
  mode: string | null;
  status: AgentSessionStatus;
  title: string | null;
  totalCostUsd: number | null;
  costEstimated: boolean;
  isLive: boolean;
  createdAt: string;
  updatedAt: string;
  isConnected: boolean;
  queuedMessages: QueuedAgentMessage[];
  archivedAt?: string | null;
  lastVerification?: AgentVerification | null;
  revision: number;
  lastResponseSequence?: number | null;
  reviewedSequence?: number | null;
  deletionPending?: boolean;
  model?: string | null;
  effort?: AgentEffort | null;
  runPurpose?: AgentRunPurpose | null;
}

export interface AgentVerification {
  command: string;
  passed: boolean;
  finishedAt: string;
}

export type QueuedAgentMessageState = "Queued" | "Delivered" | "Dropped";

export interface QueuedAgentMessage {
  id: string;
  text: string;
  createdAt: string;
  attachments?: AgentAttachment[];
  state: QueuedAgentMessageState;
  updatedAt: string;
}

export interface AgentMessageUpdated {
  sessionId: string;
  laneId: string;
  message: QueuedAgentMessage;
}

export type AgentAttachmentKind = "Image" | "File";

export type AgentAttachmentDelivery = "Native" | "Path";

export interface AgentAttachment {
  id: string;
  name: string;
  mediaType: string;
  sizeBytes: number;
  kind: AgentAttachmentKind;
  delivery: AgentAttachmentDelivery;
}

export interface UploadedAttachment {
  id: string;
  name: string;
  mediaType: string;
  sizeBytes: number;
  kind: AgentAttachmentKind;
}

export interface AgentEvent {
  sessionId: string;
  sequence: number;
  kind: AgentEventKind;
  createdAt: string;
  text: string | null;
  toolName: string | null;
  toolUseId: string | null;
  toolInput: string | null;
  filePath: string | null;
  status: AgentSessionStatus | null;
  externalSessionId: string | null;
  costUsd: number | null;
  totalCostUsd: number | null;
  inputTokens: number | null;
  outputTokens: number | null;
  isError: boolean;
  usage: AgentUsage | null;
  costSource: CostSource | null;
  toolResultData: string | null;
  attachments?: AgentAttachment[];
  media?: AgentMediaReference[];
  errorCode?: string | null;
  values?: Record<string, string> | null;
  inputResolution?: PendingInputResolution | null;
}

export interface ContinueAgentRequest {
  terminalClosed: boolean;
}

export interface StartAgentRequest {
  agentId?: string | null;
  laneId: string;
  prompt: string;
  mode?: AgentMode | null;
  attachmentIds?: string[];
  model?: string | null;
  effort?: AgentEffort | null;
  purpose?: AgentRunPurpose | null;
}

export interface ChangeAgentModelRequest {
  model: string | null;
  effort: AgentEffort | null;
}

export interface AgentSessionPage {
  sessions: AgentSession[];
  next: string | null;
}

export interface AgentSessionQuery {
  after?: string | null;
  take?: number;
  includeArchived?: boolean;
  laneId?: string | null;
}

export interface AgentEventAdded {
  sessionId: string;
  laneId: string;
  event: AgentEvent;
}

export interface AgentEventsAppended {
  sessionId: string;
  laneId: string;
  fromSequence: number;
  toSequence: number;
}

export interface AgentSessionChanged {
  sessionId: string;
  session: AgentSession;
}
