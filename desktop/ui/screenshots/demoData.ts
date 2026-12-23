export const now = "2026-12-11T14:30:00Z";

function minutesAgo(minutes: number): string {
  return new Date(Date.parse(now) - minutes * 60_000).toISOString();
}

function daysAgo(days: number): string {
  return new Date(Date.parse(now) - days * 86_400_000).toISOString();
}

export function text(value: string, code = "Demo.Text") {
  return { code, text: value, values: {} };
}

export const repositories = [
  { id: "repo-api", name: "api-gateway", path: "/Users/demo/code/api-gateway", baseBranch: "main", mainLaneId: "lane-api-main", registeredAt: daysAgo(30), taskPrefix: "API", taskPrefixes: ["API"] },
  { id: "repo-web", name: "web-app", path: "/Users/demo/code/web-app", baseBranch: "main", mainLaneId: "lane-web-main", registeredAt: daysAgo(30), taskPrefix: "WEB", taskPrefixes: ["WEB"] }
];

type ChangeKind = "Added" | "Modified" | "Deleted";

interface DemoFile {
  path: string;
  changeKind: ChangeKind;
  additions: number;
  deletions: number;
  uncommitted?: boolean;
}

interface DemoLane {
  repositoryId: string;
  slug: string;
  files: DemoFile[];
  aheadBy: number;
  createdDaysAgo: number;
}

export function commitSha(seed: string): string {
  let hash = 2166136261;
  let sha = "";
  while (sha.length < 40) {
    for (const character of seed + sha.length) {
      hash = Math.imul(hash ^ character.charCodeAt(0), 16777619) >>> 0;
    }
    sha += hash.toString(16).padStart(8, "0");
  }
  return sha.slice(0, 40);
}

export const baseCommit = commitSha("main");

export function laneId(slug: string) {
  return `lane-${slug}`;
}

function laneOf({ repositoryId, slug, files, aheadBy, createdDaysAgo }: DemoLane) {
  const repository = repositories.find((entry) => entry.id === repositoryId)!;
  return {
    id: laneId(slug),
    repositoryId,
    name: slug,
    kind: "Branch" as const,
    branch: `lf/${slug}`,
    worktreePath: `/Users/demo/.laneforge/worktrees/${repository.name}/${slug}`,
    baseBranch: "main",
    headCommit: commitSha(slug),
    aheadBy,
    behindBy: 0,
    hasUncommittedChanges: files.some((file) => file.uncommitted),
    changedFiles: files.map((file) => ({
      path: file.path,
      changeKind: file.changeKind,
      committed: !file.uncommitted,
      uncommitted: Boolean(file.uncommitted),
      additions: file.additions,
      deletions: file.deletions
    })),
    error: null,
    createdAt: daysAgo(createdDaysAgo),
    archivedAt: null,
    mergedAt: null,
    deletionPending: false
  };
}

function mainLaneOf(repositoryId: string) {
  const repository = repositories.find((entry) => entry.id === repositoryId)!;
  return {
    id: repository.mainLaneId,
    repositoryId,
    name: "main",
    kind: "Main" as const,
    branch: "main",
    worktreePath: repository.path,
    baseBranch: "main",
    headCommit: baseCommit,
    aheadBy: 0,
    behindBy: 0,
    hasUncommittedChanges: false,
    changedFiles: [],
    error: null,
    createdAt: daysAgo(30),
    archivedAt: null,
    mergedAt: null,
    deletionPending: false
  };
}

export const lanes = [
  laneOf({
    repositoryId: "repo-api",
    slug: "oauth-refresh",
    aheadBy: 3,
    createdDaysAgo: 1,
    files: [
      { path: "src/auth/token.ts", changeKind: "Modified", additions: 42, deletions: 18 },
      { path: "src/http/client.ts", changeKind: "Modified", additions: 12, deletions: 4 },
      { path: "src/auth/errors.ts", changeKind: "Modified", additions: 9, deletions: 2 },
      { path: "src/auth/refresh.ts", changeKind: "Added", additions: 64, deletions: 0 },
      { path: "tests/auth/refresh.test.ts", changeKind: "Added", additions: 88, deletions: 0, uncommitted: true },
      { path: "src/telemetry/auth.ts", changeKind: "Modified", additions: 7, deletions: 1 }
    ]
  }),
  laneOf({
    repositoryId: "repo-api",
    slug: "retry-policy",
    aheadBy: 2,
    createdDaysAgo: 1,
    files: [
      { path: "src/http/client.ts", changeKind: "Modified", additions: 31, deletions: 9 },
      { path: "src/http/retry.ts", changeKind: "Added", additions: 57, deletions: 0 },
      { path: "src/auth/errors.ts", changeKind: "Modified", additions: 14, deletions: 6, uncommitted: true },
      { path: "tests/http/retry.test.ts", changeKind: "Added", additions: 73, deletions: 0 }
    ]
  }),
  laneOf({
    repositoryId: "repo-api",
    slug: "rate-limits",
    aheadBy: 1,
    createdDaysAgo: 2,
    files: [
      { path: "src/middleware/rate-limit.ts", changeKind: "Added", additions: 48, deletions: 0 },
      { path: "src/config/limits.ts", changeKind: "Modified", additions: 6, deletions: 2 }
    ]
  }),
  laneOf({
    repositoryId: "repo-web",
    slug: "checkout-redesign",
    aheadBy: 4,
    createdDaysAgo: 1,
    files: [
      { path: "src/checkout/CheckoutPage.tsx", changeKind: "Modified", additions: 96, deletions: 41 },
      { path: "src/checkout/OrderSummary.tsx", changeKind: "Added", additions: 72, deletions: 0 },
      { path: "src/checkout/checkout.css", changeKind: "Modified", additions: 38, deletions: 22, uncommitted: true }
    ]
  }),
  laneOf({
    repositoryId: "repo-web",
    slug: "search-filters",
    aheadBy: 2,
    createdDaysAgo: 3,
    files: [{ path: "src/search/Filters.tsx", changeKind: "Modified", additions: 21, deletions: 8 }]
  })
];

export const mainLanes = repositories.map((repository) => mainLaneOf(repository.id));

const overlaps: Record<string, unknown[]> = {
  "repo-api": [
    {
      path: "src/http/client.ts",
      lanes: [
        { laneId: laneId("oauth-refresh"), laneName: "oauth-refresh", laneBranch: "lf/oauth-refresh", changeKind: "Modified", committed: true, uncommitted: false },
        { laneId: laneId("retry-policy"), laneName: "retry-policy", laneBranch: "lf/retry-policy", changeKind: "Modified", committed: true, uncommitted: false }
      ],
      risk: "High",
      summary: text("Both lanes rewrite the request error path: retry-policy wraps provider errors that oauth-refresh still expects raw.")
    },
    {
      path: "src/auth/errors.ts",
      lanes: [
        { laneId: laneId("oauth-refresh"), laneName: "oauth-refresh", laneBranch: "lf/oauth-refresh", changeKind: "Modified", committed: true, uncommitted: false },
        { laneId: laneId("retry-policy"), laneName: "retry-policy", laneBranch: "lf/retry-policy", changeKind: "Modified", committed: false, uncommitted: true }
      ],
      risk: "Low",
      summary: text("Separate additions to the error list.")
    }
  ]
};

export function radarFor(repositoryId: string) {
  return {
    repositoryId,
    baseBranch: "main",
    baseCommit,
    analyzedAt: minutesAgo(1),
    lanes: [...mainLanes, ...lanes].filter((lane) => lane.repositoryId === repositoryId),
    overlaps: overlaps[repositoryId] ?? [],
    error: null
  };
}

interface DemoAgent {
  id: string;
  agentId: "claude-code" | "codex";
  repositoryId: string;
  slug: string;
  title: string;
  status: "Running" | "Idle" | "Stopped";
  cost: number;
  minutesAgo: number;
  model: string;
  effort: "low" | "medium" | "high" | "max" | null;
  lastResponseSequence?: number;
  reviewedSequence?: number;
}

function agentOf(demo: DemoAgent) {
  const lane = lanes.find((entry) => entry.id === laneId(demo.slug))!;
  return {
    id: demo.id,
    kind: "Managed",
    agentId: demo.agentId,
    repositoryId: demo.repositoryId,
    laneId: lane.id,
    externalSessionId: `external-${demo.id}`,
    cwd: lane.worktreePath,
    mode: "acceptEdits",
    status: demo.status,
    title: demo.title,
    totalCostUsd: demo.cost,
    costEstimated: false,
    isLive: demo.status !== "Stopped",
    createdAt: minutesAgo(demo.minutesAgo + 40),
    updatedAt: minutesAgo(demo.minutesAgo),
    isConnected: false,
    queuedMessages: [],
    revision: 1,
    archivedAt: null,
    lastVerification: null,
    lastResponseSequence: demo.lastResponseSequence ?? null,
    reviewedSequence: demo.reviewedSequence ?? null,
    deletionPending: false,
    model: demo.model,
    effort: demo.effort,
    runPurpose: null
  };
}

export const agents = [
  agentOf({ id: "agent-retry", agentId: "claude-code", repositoryId: "repo-api", slug: "retry-policy", title: "Harden HTTP retries", status: "Running", cost: 1.79, minutesAgo: 0, model: "opus", effort: "high" }),
  agentOf({ id: "agent-oauth", agentId: "codex", repositoryId: "repo-api", slug: "oauth-refresh", title: "Fix the OAuth refresh regression", status: "Running", cost: 1.42, minutesAgo: 1, model: "gpt-5.6", effort: "medium" }),
  agentOf({
    id: "agent-limits",
    agentId: "claude-code",
    repositoryId: "repo-api",
    slug: "rate-limits",
    title: "Add per-client rate limits",
    status: "Idle",
    cost: 0.81,
    minutesAgo: 6,
    model: "sonnet",
    effort: "medium",
    lastResponseSequence: 7,
    reviewedSequence: 0
  }),
  agentOf({ id: "agent-checkout", agentId: "claude-code", repositoryId: "repo-web", slug: "checkout-redesign", title: "Redesign the checkout summary", status: "Running", cost: 1.64, minutesAgo: 3, model: "sonnet", effort: "high" }),
  agentOf({
    id: "agent-search",
    agentId: "codex",
    repositoryId: "repo-web",
    slug: "search-filters",
    title: "Add faceted search filters",
    status: "Idle",
    cost: 0.62,
    minutesAgo: 40,
    model: "gpt-5.6",
    effort: "medium",
    lastResponseSequence: 4,
    reviewedSequence: 4
  })
];

export const agentModels = {
  agents: [
    {
      agentId: "claude-code",
      defaultEffortLevels: ["low", "medium", "high", "max"],
      models: [
        { id: "opus", displayName: "Opus 5.5", supportsEffort: true, effortLevels: ["low", "medium", "high", "max"] },
        { id: "sonnet", displayName: "Sonnet 5.5", supportsEffort: true, effortLevels: ["low", "medium", "high", "max"] },
        { id: "haiku", displayName: "Haiku 5.5", supportsEffort: false, effortLevels: [] }
      ]
    },
    {
      agentId: "codex",
      defaultEffortLevels: ["low", "medium", "high"],
      models: [
        { id: "gpt-5.6", displayName: "GPT-5.6", supportsEffort: true, effortLevels: ["low", "medium", "high"] },
        { id: "gpt-5.6-mini", displayName: "GPT-5.6 mini", supportsEffort: true, effortLevels: ["low", "medium", "high"] }
      ]
    }
  ]
};

function event(sessionId: string, sequence: number, minutes: number, overrides: Record<string, unknown>) {
  return {
    sessionId,
    sequence,
    kind: "Text",
    createdAt: minutesAgo(minutes),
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

function usage(model: string, contextTokens: number, contextWindow: number) {
  return {
    model,
    inputTokens: 18_000,
    cachedInputTokens: 120_000,
    cacheWriteTokens: 4_000,
    outputTokens: 3_200,
    reasoningTokens: 0,
    contextTokens,
    contextWindow,
    occurredAt: null
  };
}

function tool(sessionId: string, sequence: number, minutes: number, name: string, input: unknown, result: string, data?: unknown) {
  const id = `${sessionId}-tool-${sequence}`;
  return [
    event(sessionId, sequence, minutes, { kind: "ToolUse", toolName: name, toolUseId: id, toolInput: JSON.stringify(input) }),
    event(sessionId, sequence + 1, minutes, {
      kind: "ToolResult",
      toolUseId: id,
      text: result,
      toolResultData: data === undefined ? null : JSON.stringify(data)
    })
  ];
}

const retryWorktree = lanes.find((lane) => lane.id === laneId("retry-policy"))!.worktreePath;

const retryEdit = {
  file_path: `${retryWorktree}/src/http/retry.ts`,
  old_string: "const delayMs = 500;",
  new_string: "const delayMs = Math.min(200 * 2 ** attempt, 5_000);\nconst jitterMs = Math.random() * delayMs * 0.2;"
};

export const events: Record<string, ReturnType<typeof event>[]> = {
  "agent-retry": [
    event("agent-retry", 1, 35, { kind: "Prompt", text: "Retries should back off exponentially and stop once the retry budget is spent." }),
    ...tool("agent-retry", 2, 30, "Grep", { pattern: "withRetry", path: "src", output_mode: "files_with_matches" }, "src/http/client.ts\nsrc/http/retry.ts"),
    ...tool("agent-retry", 4, 28, "Read", { file_path: `${retryWorktree}/src/http/retry.ts` }, "export async function withRetry(request) {\n  const delayMs = 500;\n}"),
    ...tool("agent-retry", 6, 22, "Edit", retryEdit, "The file has been updated."),
    ...tool("agent-retry", 8, 12, "Bash", { command: "pnpm test tests/http", description: "Run HTTP tests" }, "✓ 41 passed (1.9s)"),
    event("agent-retry", 10, 2, { kind: "Text", text: "Backoff now doubles from 200 ms up to 5 s with jitter, and the HTTP tests pass. Next I want to run the integration suite against the staging mock." }),
    event("agent-retry", 11, 1, { kind: "Usage", usage: usage("claude-opus-5-5", 74_000, 200_000) })
  ],
  "agent-oauth": [
    event("agent-oauth", 1, 30, { kind: "Prompt", text: "Refresh tokens fail after the provider rotates them. Fix the regression and cover it with tests." }),
    event("agent-oauth", 2, 10, { kind: "Text", text: "Token rotation now replaces the whole family and rejects replays. Writing the refresh tests." }),
    event("agent-oauth", 3, 2, { kind: "Usage", usage: usage("gpt-5.6", 98_000, 258_000) })
  ],
  "agent-limits": [
    event("agent-limits", 1, 40, { kind: "Prompt", text: "Add a per-client rate limit with a configurable burst." }),
    ...tool("agent-limits", 2, 30, "Bash", { command: "pnpm test", description: "Run the test suite" }, "✓ 212 passed (8.4s)"),
    event("agent-limits", 4, 7, { kind: "Usage", usage: usage("claude-sonnet-5-5", 52_000, 200_000) }),
    event("agent-limits", 7, 6, { kind: "Text", text: "Done. Clients get 60 requests per minute with a burst of 20, configurable in `limits.ts`. All 212 tests pass." })
  ],
  "agent-checkout": [
    event("agent-checkout", 1, 25, { kind: "Prompt", text: "Redesign the checkout summary: group items, show totals in a sticky card and keep it accessible." }),
    event("agent-checkout", 2, 3, { kind: "Text", text: "The summary is now a labelled section with a sticky totals card. Updating the checkout tests." }),
    event("agent-checkout", 3, 3, { kind: "Usage", usage: usage("claude-sonnet-5-5", 121_000, 200_000) })
  ],
  "agent-search": [
    event("agent-search", 1, 60, { kind: "Prompt", text: "Add faceted filters to the search page." }),
    event("agent-search", 4, 40, { kind: "Text", text: "Facets for brand, price and rating are in, with URL state. Ready for review." })
  ]
};

export const pendingInputs = [
  {
    id: "pending-retry",
    sessionId: "agent-retry",
    laneId: laneId("retry-policy"),
    kind: "Approval",
    source: "Managed",
    status: "Open",
    action: "RunCommand",
    title: "Run the integration tests?",
    detail: "pnpm test:integration --filter http",
    reason: null,
    workingDirectory: retryWorktree,
    toolName: "Bash",
    toolUseId: "agent-retry-tool-12",
    toolInput: JSON.stringify({ command: "pnpm test:integration --filter http", description: "Run the HTTP integration tests" }),
    questions: [],
    canAllowForSession: true,
    isSubagent: false,
    createdAt: minutesAgo(1),
    resolvedAt: null,
    decision: null
  }
];

export const usageLimits = {
  agents: [
    {
      agentId: "claude-code",
      state: "Available",
      plan: "Max",
      windows: [
        { id: "session", kind: "Session", label: "5-hour window", scope: null, usedPercent: 42, resetsAt: "2026-12-11T17:00:00Z", windowMinutes: 300 },
        { id: "weekly", kind: "Weekly", label: "Weekly", scope: null, usedPercent: 31, resetsAt: "2026-12-15T08:00:00Z", windowMinutes: 10080 }
      ],
      credits: null,
      limitReached: false,
      fetchedAt: minutesAgo(1),
      refreshedAt: minutesAgo(1),
      message: null
    },
    {
      agentId: "codex",
      state: "Available",
      plan: "Pro",
      windows: [
        { id: "session", kind: "Session", label: "5-hour window", scope: null, usedPercent: 27, resetsAt: "2026-12-11T18:10:00Z", windowMinutes: 300 },
        { id: "weekly", kind: "Weekly", label: "Weekly", scope: null, usedPercent: 54, resetsAt: "2026-12-14T09:00:00Z", windowMinutes: 10080 }
      ],
      credits: null,
      limitReached: false,
      fetchedAt: minutesAgo(1),
      refreshedAt: minutesAgo(1),
      message: null
    }
  ]
};

export const laneTokens = {
  from: minutesAgo(180),
  to: now,
  totalTokens: 3_820_000,
  lanes: [
    { laneId: laneId("retry-policy"), repositoryId: "repo-api", repositoryName: "api-gateway", laneName: "retry-policy", branch: "lf/retry-policy", kind: "Branch", removed: false, agentId: "claude-code", tokens: 1_850_000, costUsd: 1.79, costEstimated: false },
    { laneId: laneId("oauth-refresh"), repositoryId: "repo-api", repositoryName: "api-gateway", laneName: "oauth-refresh", branch: "lf/oauth-refresh", kind: "Branch", removed: false, agentId: "codex", tokens: 1_240_000, costUsd: 1.42, costEstimated: false },
    { laneId: laneId("rate-limits"), repositoryId: "repo-api", repositoryName: "api-gateway", laneName: "rate-limits", branch: "lf/rate-limits", kind: "Branch", removed: false, agentId: "claude-code", tokens: 730_000, costUsd: 0.81, costEstimated: false }
  ]
};

const labels = {
  auth: { id: "label-auth", name: "auth", color: "#9b7be0" },
  http: { id: "label-http", name: "http", color: "#3b82f6" },
  ux: { id: "label-ux", name: "ux", color: "#e0a23b" }
};

export const repositoryLabels: Record<string, unknown[]> = {
  "repo-api": [labels.auth, labels.http],
  "repo-web": [labels.ux]
};

interface DemoTask {
  repositoryId: string;
  number: number;
  title: string;
  status: "backlog" | "todo" | "in-progress" | "review" | "done";
  priority: "none" | "urgent" | "high" | "medium" | "low";
  rank: string;
  labels?: unknown[];
  laneIds?: string[];
  checklist?: { done: number; total: number };
  needsYou?: boolean;
}

function taskOf(demo: DemoTask) {
  const prefix = repositories.find((entry) => entry.id === demo.repositoryId)!.taskPrefix;
  return {
    id: `task-${prefix}-${demo.number}`,
    repositoryId: demo.repositoryId,
    number: demo.number,
    key: `${prefix}-${demo.number}`,
    title: demo.title,
    description: "",
    status: demo.status,
    priority: demo.priority,
    rank: demo.rank,
    revision: 1,
    labels: demo.labels ?? [],
    laneIds: demo.laneIds ?? [],
    checklist: demo.checklist ?? { done: 0, total: 0 },
    attachments: [],
    needsYou: demo.needsYou ?? false,
    issue: null,
    createdBy: null,
    updatedBy: null,
    createdAt: daysAgo(3),
    updatedAt: minutesAgo(10),
    statusChangedAt: minutesAgo(10),
    archivedAt: null,
    deletedAt: null
  };
}

export const tasks = [
  taskOf({ repositoryId: "repo-api", number: 18, title: "Rotate the token signing keys", status: "backlog", priority: "medium", rank: "a", labels: [labels.auth] }),
  taskOf({ repositoryId: "repo-web", number: 9, title: "Dark mode for the order emails", status: "backlog", priority: "low", rank: "b", labels: [labels.ux] }),
  taskOf({ repositoryId: "repo-api", number: 16, title: "Document the public rate limits", status: "todo", priority: "low", rank: "a" }),
  taskOf({ repositoryId: "repo-web", number: 7, title: "Faceted search filters", status: "todo", priority: "medium", rank: "b", labels: [labels.ux], laneIds: [laneId("search-filters")] }),
  taskOf({ repositoryId: "repo-api", number: 14, title: "Harden HTTP retries", status: "in-progress", priority: "high", rank: "a", labels: [labels.http], laneIds: [laneId("retry-policy")], checklist: { done: 2, total: 3 }, needsYou: true }),
  taskOf({ repositoryId: "repo-api", number: 12, title: "Fix the OAuth refresh regression", status: "in-progress", priority: "urgent", rank: "b", labels: [labels.auth], laneIds: [laneId("oauth-refresh")], checklist: { done: 1, total: 2 } }),
  taskOf({ repositoryId: "repo-web", number: 5, title: "Redesign the checkout summary", status: "in-progress", priority: "high", rank: "c", labels: [labels.ux], laneIds: [laneId("checkout-redesign")] }),
  taskOf({ repositoryId: "repo-api", number: 15, title: "Per-client rate limits", status: "review", priority: "medium", rank: "a", labels: [labels.http], laneIds: [laneId("rate-limits")], checklist: { done: 3, total: 3 } }),
  taskOf({ repositoryId: "repo-api", number: 10, title: "Readiness endpoint", status: "done", priority: "none", rank: "a" })
];

export const diffFile = {
  path: "src/auth/token.ts",
  original: [
    "import { tokens } from \"./tokens\";",
    "import { sessions } from \"./sessions\";",
    "",
    "export async function refresh(token: Token) {",
    "  return client.refresh(token);",
    "}",
    "",
    "export async function revoke(id: SessionId) {",
    "  await sessions.remove(id);",
    "}",
    ""
  ].join("\n"),
  modified: [
    "import { tokens } from \"./tokens\";",
    "import { sessions } from \"./sessions\";",
    "import { metrics } from \"../telemetry\";",
    "import { ReplayError } from \"./errors\";",
    "",
    "export async function refresh(token: Token) {",
    "  metrics.refreshStarted(\"oauth\");",
    "  const result = await tokens.rotate(token);",
    "  if (result.replayed) throw new ReplayError();",
    "  await sessions.save(result.session);",
    "  metrics.refreshDone(result.latencyMs);",
    "  return result.session;",
    "}",
    "",
    "export async function revoke(id: SessionId) {",
    "  await tokens.revokeFamily(id);",
    "  await sessions.remove(id);",
    "}",
    ""
  ].join("\n")
};

export const history = {
  commits: [
    { sha: commitSha("metrics"), subject: "Emit refresh metrics", author: "Codex", committedAt: minutesAgo(12), files: [{ path: "src/telemetry/auth.ts", changeKind: "Modified" }] },
    { sha: commitSha("replay"), subject: "Cover replay rejection", author: "Codex", committedAt: minutesAgo(18), files: [{ path: "src/auth/refresh.ts", changeKind: "Added" }] },
    { sha: commitSha("rotation"), subject: "Add token rotation", author: "Codex", committedAt: minutesAgo(24), files: [{ path: "src/auth/token.ts", changeKind: "Modified" }] }
  ],
  stashes: []
};
