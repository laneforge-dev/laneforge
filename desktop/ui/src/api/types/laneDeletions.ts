export type LaneDeletionMode = "Now" | "WhenIdle";

export type LaneDeletionStatus = "Waiting" | "Deleting";

export interface DeleteLaneRequest {
  mode: LaneDeletionMode;
  removeWorktree: boolean;
  removeAgentFiles: boolean;
}

export interface LaneDeletionRun {
  id: string;
  agentId: string;
  title: string | null;
  running: boolean;
  transcripts: string[];
  agentFiles: string[];
  attachments: number;
}

export interface LaneDeletionPreview {
  laneId: string;
  worktreePath: string | null;
  branch: string | null;
  canRemoveWorktree: boolean;
  pending: LaneDeletionStatus | null;
  runs: LaneDeletionRun[];
}

export interface LaneDeletionResult {
  deletionId: string;
  status: LaneDeletionStatus;
}

export interface AgentDeleted {
  sessionId: string;
  laneId: string;
}
