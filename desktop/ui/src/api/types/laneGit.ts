import type { DisplayText } from "./common";
import type { FileChangeKind } from "./radar";

export type LaneGitOperation = "None" | "Merge" | "Rebase";

export type LaneGitOutcome = "Succeeded" | "Conflict" | "Failed";

export interface LaneGitFile {
  path: string;
  changeKind: FileChangeKind;
}

export interface LaneGitStatus {
  branch: string | null;
  baseBranch: string;
  aheadOfBase: number;
  behindBase: number;
  upstream: string | null;
  aheadOfUpstream: number;
  behindUpstream: number;
  hasRemote: boolean;
  uncommittedFiles: LaneGitFile[];
  operation: LaneGitOperation;
  conflictedFiles: string[];
  conflictMarkersRemain: boolean;
  agentRunning: boolean;
  localMergeBlocker: DisplayText | null;
  commitSubjects: string[];
}

export interface LaneGitResult {
  outcome: LaneGitOutcome;
  output: DisplayText;
  conflictedFiles: string[];
  resolvePrompt: string | null;
}

export type GitHubAvailability = "Available" | "NoGitHubRemote" | "CliMissing" | "SignedOut";

export type PullRequestState = "Open" | "Closed" | "Merged";

export type PullRequestChecks = "None" | "Pending" | "Passing" | "Failing";

export type PullRequestReview = "None" | "ReviewRequired" | "Approved" | "ChangesRequested";

export type PullRequestMergeMethod = "Merge" | "Squash" | "Rebase";

export interface LanePullRequest {
  number: number;
  title: string;
  url: string;
  state: PullRequestState;
  isDraft: boolean;
  checks: PullRequestChecks;
  review: PullRequestReview;
  mergeable: boolean | null;
}

export interface LanePullRequestStatus {
  gitHub: GitHubAvailability;
  message: string | null;
  pullRequest: LanePullRequest | null;
}

export interface CreatePullRequestRequest {
  title: string;
  body: string;
  confirmed: boolean;
  draft: boolean;
}

export interface CreatePullRequestResponse {
  url: string;
}

export interface MergePullRequestRequest {
  method: PullRequestMergeMethod;
  deleteBranch: boolean;
}

export type LaneSyncKind = "pull" | "update";
