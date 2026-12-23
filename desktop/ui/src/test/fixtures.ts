import type { AgentEvent, AgentSession } from "../api/types/agents";
import type { AgentCatalog, AgentCatalogEntry, AgentModels } from "../api/types/agentCatalog";
import type { DisplayText } from "../api/types/common";
import type { ChangedFile, Lane, RadarSnapshot } from "../api/types/radar";
import type { Repository } from "../api/types/repositories";
import type { Settings } from "../api/types/settings";

export function changedFile(path: string, changeKind: ChangedFile["changeKind"] = "Modified"): ChangedFile {
  return { path, changeKind, committed: true, uncommitted: false };
}

export function session(overrides: Partial<AgentSession> = {}): AgentSession {
  return {
    id: "agent-1",
    kind: "Managed",
    agentId: "claude-code",
    repositoryId: "repo-1",
    laneId: "lane-1",
    externalSessionId: "external-1",
    cwd: "/lanes/repo/login",
    mode: "acceptEdits",
    status: "Idle",
    title: "Refactor login",
    totalCostUsd: 0.42,
    costEstimated: false,
    isLive: true,
    createdAt: "2026-11-23T10:00:00Z",
    updatedAt: "2026-11-23T10:05:00Z",
    isConnected: false,
    queuedMessages: [],
    revision: 0,
    ...overrides
  };
}

export function event(sequence: number, overrides: Partial<AgentEvent> = {}): AgentEvent {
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
    id: "lane-1",
    repositoryId: "repo-1",
    name: "login",
    kind: "Branch",
    branch: "lf/login",
    worktreePath: "/lanes/repo/login",
    baseBranch: "main",
    headCommit: "a".repeat(40),
    aheadBy: 1,
    behindBy: 0,
    hasUncommittedChanges: false,
    changedFiles: [],
    error: null,
    createdAt: "2026-11-23T09:00:00Z",
    archivedAt: null,
    mergedAt: null,
    deletionPending: false,
    ...overrides
  };
}

export function mainLane(overrides: Partial<Lane> = {}): Lane {
  return lane({ id: "main-1", name: "main", kind: "Main", branch: "main", worktreePath: "/code/repo", aheadBy: 0, ...overrides });
}

export function repository(overrides: Partial<Repository> = {}): Repository {
  return {
    id: "repo-1",
    name: "repo",
    path: "/code/repo",
    baseBranch: "main",
    mainLaneId: "main-1",
    registeredAt: "2026-11-20T10:00:00Z",
    ...overrides
  };
}

export function catalogAgent(overrides: Partial<AgentCatalogEntry> = {}): AgentCatalogEntry {
  return {
    agentId: "claude-code",
    displayName: "Claude",
    liveMode: "Exclusive",
    canForkActiveSession: true,
    hasUsageLimits: true,
    readiness: {
      state: "Ready",
      failedStep: null,
      message: { code: "Agent.Ready", text: "Signed in and ready to start.", values: {} },
      executablePath: "/usr/local/bin/claude",
      version: "2.1.0",
      warnings: [],
      checkedAt: "2026-11-23T10:00:00Z"
    },
    hooks: { status: "Installed", message: null },
    ...overrides
  };
}

export function codexAgent(overrides: Partial<AgentCatalogEntry> = {}): AgentCatalogEntry {
  return catalogAgent({
    agentId: "codex",
    displayName: "Codex",
    liveMode: "Shared",
    canForkActiveSession: false,
    readiness: { ...catalogAgent().readiness, executablePath: "/usr/local/bin/codex", version: "0.178.0" },
    ...overrides
  });
}

export function agentCatalog(overrides: Partial<AgentCatalog> = {}): AgentCatalog {
  return {
    agents: [catalogAgent(), codexAgent()],
    tools: {
      git: { readiness: "Ready", executablePath: "/usr/bin/git", version: "2.50.0", minimumVersion: "2.40.0", message: { code: "Git.Ready", text: "Ready", values: {} } },
      gitHub: { found: true, version: "2.80.0", signedIn: true, account: "octocat" }
    },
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

export function displayText(text: string, code = "Test.Text"): DisplayText {
  return { code, text, values: {} };
}

export function settings(overrides: Partial<Settings> = {}): Settings {
  return {
    defaultMode: "acceptEdits",
    editor: null,
    discoverSessions: true,
    agents: [],
    ...overrides
  };
}

export function agentModels(): AgentModels[] {
  return [
    {
      agentId: "claude-code",
      defaultEffortLevels: ["low", "medium", "high", "max"],
      models: [
        { id: "opus", displayName: "Opus 5.5", supportsEffort: true, effortLevels: ["low", "medium", "high", "max"] },
        { id: "sonnet", displayName: "Sonnet 5.5", supportsEffort: true, effortLevels: ["low", "medium", "high"] },
        { id: "haiku", displayName: "Haiku 5.5", supportsEffort: false, effortLevels: [] }
      ]
    },
    {
      agentId: "codex",
      defaultEffortLevels: ["low", "medium", "high", "max"],
      models: [
        { id: "gpt-6.3-astra", displayName: "GPT-6.3-Astra", supportsEffort: true, effortLevels: ["low", "medium", "high", "max"] },
        { id: "gpt-6-luna", displayName: "GPT-6-Luna", supportsEffort: true, effortLevels: ["low", "medium", "high", "max"] }
      ]
    }
  ];
}
