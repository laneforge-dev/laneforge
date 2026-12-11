import type { AgentSession, AgentVendor } from "./agents";

export type SessionImportFolderState = "Registered" | "GitRepository" | "NotGit" | "Missing";

export type SessionImportSkipReason = "NotRegistered" | "NotFound";

export interface SessionImportCandidate {
  vendor: AgentVendor;
  externalSessionId: string;
  title: string | null;
  lastActivityAt: string;
  imported: boolean;
  sessionId: string | null;
  branch?: string | null;
  firstPrompt?: string | null;
}

export interface SessionImportDetails {
  vendor: AgentVendor;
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
  repositoryPath: string | null;
  sessions: SessionImportCandidate[];
}

export interface ScanSessionsResponse {
  folders: SessionImportFolder[];
}

export interface SessionImportKey {
  vendor: AgentVendor;
  externalSessionId: string;
}

export interface SessionImportSkip extends SessionImportKey {
  reason: SessionImportSkipReason;
}

export interface ImportSessionsResponse {
  imported: AgentSession[];
  skipped: SessionImportSkip[];
}
