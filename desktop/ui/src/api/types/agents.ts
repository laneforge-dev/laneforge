import type { AgentMediaReference } from "./media";

export type AgentVendor = "ClaudeCode" | "Codex";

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
  | "InputResolved";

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
}

export type AgentMode = "acceptEdits" | "plan" | "default";

export interface AgentSession {
  id: string;
  kind: AgentSessionKind;
  vendor: AgentVendor;
  repositoryId: string | null;
  laneId: string | null;
  externalSessionId: string | null;
  cwd: string;
  mode: string | null;
  status: AgentSessionStatus;
  title: string | null;
  totalCostUsd: number | null;
  costEstimated: boolean;
  conciseResponses: boolean;
  compactCommandOutput: boolean;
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
  agentId: string;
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
}

export interface ContinueAgentRequest {
  terminalClosed: boolean;
}

export interface StartAgentRequest {
  vendor?: AgentVendor | null;
  repositoryId: string;
  laneName: string;
  prompt: string;
  mode?: AgentMode | null;
  conciseResponses?: boolean | null;
  compactCommandOutput?: boolean | null;
  baseBranch?: string | null;
  attachmentIds?: string[];
}

export interface CreatePullRequestRequest {
  title: string;
  body: string;
  confirmed: boolean;
}

export interface CreatePullRequestResponse {
  url: string;
}
