import type { AgentSession } from "./agents";

export type SessionImportFolderState = "Registered" | "GitRepository" | "NotGit" | "Missing";

export type SessionImportSkipReason = "NotRegistered" | "NotFound" | "Deleted" | "TooOld";

export interface SessionImportCandidate {
  agentId: string;
  externalSessionId: string;
  title: string | null;
  lastActivityAt: string;
  imported: boolean;
  sessionId: string | null;
  branch?: string | null;
  firstPrompt?: string | null;
}

export interface SessionImportDetails {
  agentId: string;
  externalSessionId: string;
  title: string | null;
  firstPrompt: string | null;
  messageCount: number;
  model: string | null;
  cwd: string | null;
  branch: string | null;
  transcriptPath: string;
  lastActivityAt: string;
  truncated: boolean;
}

export interface SessionImportFolder {
  path: string;
  state: SessionImportFolderState;
  repositoryId: string | null;
  laneId: string | null;
  repositoryPath: string | null;
  sessions: SessionImportCandidate[];
}

export interface ScanSessionsResponse {
  folders: SessionImportFolder[];
}

export interface SessionImportKey {
  agentId: string;
  externalSessionId: string;
}

export interface SessionImportSkip extends SessionImportKey {
  reason: SessionImportSkipReason;
}

export interface ImportSessionsResponse {
  imported: AgentSession[];
  skipped: SessionImportSkip[];
}
