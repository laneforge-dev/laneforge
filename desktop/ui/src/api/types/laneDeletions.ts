import type { AgentVendor } from "./agents";

export interface DeleteLaneRequest {
  removeWorktree: boolean;
  removeAgentFiles: boolean;
  whenFinished: boolean;
}

export interface LaneDeletionRun {
  id: string;
  vendor: AgentVendor;
  title?: string | null;
  running: boolean;
  transcripts: string[];
  agentFiles: string[];
  attachments: number;
}

export interface LaneDeletionPreview {
  laneId: string;
  isMain: boolean;
  worktreePath?: string | null;
  branch?: string | null;
  canRemoveWorktree: boolean;
  pending: boolean;
  runs: LaneDeletionRun[];
}

export interface LaneDeletionResult {
  deletedRuns: number;
  pendingRuns: number;
  worktreeRemoved: boolean;
}

export interface AgentDeleted {
  id: string;
}
