import type { DisplayText } from "./common";
import type { LaneGitOperation } from "./laneGit";
import type { Repository } from "./repositories";

export type FileChangeKind = "Added" | "Modified" | "Deleted";

export type LaneKind = "Branch" | "Main" | "Output";

export interface ChangedFile {
  path: string;
  changeKind: FileChangeKind;
  committed: boolean;
  uncommitted: boolean;
  additions?: number;
  deletions?: number;
}

export interface CreateLaneRequest {
  name: string;
  baseBranch?: string | null;
  branch?: string | null;
}

export interface RenameLaneRequest {
  name: string;
}

export interface Lane {
  id: string;
  repositoryId: string;
  name: string;
  kind: LaneKind;
  branch: string | null;
  worktreePath: string | null;
  baseBranch: string;
  headCommit: string;
  aheadBy: number;
  behindBy: number;
  hasUncommittedChanges: boolean;
  changedFiles: ChangedFile[];
  error: DisplayText | null;
  createdAt: string;
  archivedAt: string | null;
  mergedAt: string | null;
  deletionPending: boolean;
  operation?: LaneGitOperation;
  conflictCount?: number;
  baseConflictFiles?: string[];
}

export interface OverlapLane {
  laneId: string;
  laneName: string;
  laneBranch?: string | null;
  changeKind: FileChangeKind;
  committed: boolean;
  uncommitted: boolean;
}

export type OverlapRisk = "Low" | "High";

export interface Overlap {
  path: string;
  lanes: OverlapLane[];
  risk: OverlapRisk;
  summary: DisplayText;
}

export interface RadarSnapshot {
  repositoryId: string;
  baseBranch: string;
  baseCommit: string;
  analyzedAt: string;
  lanes: Lane[];
  overlaps: Overlap[];
  error: DisplayText | null;
}

export interface RadarUpdated {
  repositoryId: string;
  snapshot: RadarSnapshot;
}

export interface RepositoryAdded {
  repository: Repository;
}

export interface RepositoryRemoved {
  repositoryId: string;
}

export interface LaneDiff {
  repositoryId: string;
  laneId: string;
  baseBranch: string;
  mergeBaseCommit: string;
  headCommit: string;
  changedFiles: ChangedFile[];
}

export interface LaneFile {
  repositoryId: string;
  laneId: string;
  path: string;
  mergeBaseCommit: string;
  original: string | null;
  modified: string | null;
  isBinary: boolean;
  isTooLarge: boolean;
}

export type RevisionKind = "commit" | "stash";

export interface DiffFileContent {
  path: string;
  original: string | null;
  modified: string | null;
  isBinary: boolean;
  isTooLarge: boolean;
}

export interface LaneRevisionFile extends DiffFileContent {
  repositoryId: string;
  laneId: string;
  commit: string;
  parentCommit: string | null;
}

export interface HistoryFile {
  path: string;
  changeKind: FileChangeKind;
}

export interface LaneCommit {
  sha: string;
  subject: string;
  author: string;
  committedAt: string;
  files: HistoryFile[];
}

export interface LaneStash {
  reference: string;
  sha: string;
  message: string;
  createdAt: string;
  files: HistoryFile[];
}

export interface LaneHistory {
  repositoryId: string;
  laneId: string;
  commits: LaneCommit[];
  uncommitted: HistoryFile[];
  stashes: LaneStash[];
  hasMoreCommits: boolean;
}
