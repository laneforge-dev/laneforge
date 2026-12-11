import type { AgentEvent, AgentSession } from "../api/types/agents";
import type { ChangedFile, Lane, RadarSnapshot } from "../api/types/radar";

export function changedFile(path: string, changeKind: ChangedFile["changeKind"] = "Modified"): ChangedFile {
  return { path, changeKind, committed: true, uncommitted: false };
}

export function session(overrides: Partial<AgentSession> = {}): AgentSession {
  return {
    id: "agent-1",
    kind: "Managed",
    vendor: "ClaudeCode",
    repositoryId: "repo-1",
    laneId: "lane-1",
    externalSessionId: "external-1",
    cwd: "/lanes/repo/login",
    mode: "acceptEdits",
    status: "Idle",
    title: "Refactor login",
    totalCostUsd: 0.42,
    costEstimated: false,
    conciseResponses: false,
    compactCommandOutput: false,
    isLive: true,
    createdAt: "2026-11-23T10:00:00Z",
    updatedAt: "2026-11-23T10:05:00Z",
    isConnected: false,
    queuedMessages: [],
    revision: 0,
    ...overrides
  };
}

export function event(sequence: number, overrides: Partial<AgentEvent>): AgentEvent {
  return {
    sessionId: "agent-1",
    sequence,
    kind: "Text",
    createdAt: "2026-11-23T10:00:00Z",
    text: null,
    toolName: null,
    toolUseId: null,
    toolInput: null,
    filePath: null,
    status: null,
    externalSessionId: null,
    costUsd: null,
    totalCostUsd: null,
    inputTokens: null,
    outputTokens: null,
    isError: false,
    usage: null,
    costSource: null,
    toolResultData: null,
    ...overrides
  };
}

export function lane(overrides: Partial<Lane> = {}): Lane {
  return {
    id: "branch:lf/login",
    name: "lf/login",
    kind: "Worktree",
    branch: "lf/login",
    worktreePath: "/lanes/repo/login",
    isMainWorktree: false,
    headCommit: "a".repeat(40),
    aheadBy: 1,
    behindBy: 0,
    hasUncommittedChanges: false,
    changedFiles: [],
    error: null,
    archivedAt: null,
    ...overrides
  };
}

export function snapshot(overrides: Partial<RadarSnapshot> = {}): RadarSnapshot {
  return {
    repositoryId: "repo-1",
    baseBranch: "main",
    baseCommit: "b".repeat(40),
    analyzedAt: "2026-11-23T10:00:00Z",
    lanes: [],
    overlaps: [],
    error: null,
    ...overrides
  };
}
