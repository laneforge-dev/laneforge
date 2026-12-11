// Illustrative demo data for the README screenshots. Every name, path and number is made up.

export const now = "2026-12-11T14:30:00Z";

function minutesAgo(minutes: number): string {
  return new Date(Date.parse(now) - minutes * 60_000).toISOString();
}

function daysAgo(days: number): string {
  return new Date(Date.parse(now) - days * 86_400_000).toISOString();
}

export const repositories = [
  { id: "repo-api", name: "api-gateway", path: "/Users/demo/code/api-gateway", baseBranch: "main", registeredAt: daysAgo(30) },
  { id: "repo-web", name: "web-app", path: "/Users/demo/code/web-app", baseBranch: "main", registeredAt: daysAgo(30) }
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
  archived?: boolean;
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

function laneOf({ repositoryId, slug, files, aheadBy, archived }: DemoLane) {
  const repository = repositories.find((entry) => entry.id === repositoryId)!;
  return {
    id: `branch:lf/${slug}`,
    name: `lf/${slug}`,
    kind: "Worktree" as const,
    branch: `lf/${slug}`,
    worktreePath: `${repository.path}/.laneforge/${slug}`,
    isMainWorktree: false,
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
    archivedAt: archived ? daysAgo(2) : null
  };
}

export const lanes = [
  laneOf({
    repositoryId: "repo-api",
    slug: "oauth-refresh",
    aheadBy: 3,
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
    files: [
      { path: "src/middleware/rate-limit.ts", changeKind: "Added", additions: 48, deletions: 0 },
      { path: "src/config/limits.ts", changeKind: "Modified", additions: 6, deletions: 2 }
    ]
  }),
  laneOf({
    repositoryId: "repo-web",
    slug: "checkout-redesign",
    aheadBy: 4,
    files: [
      { path: "src/checkout/CheckoutPage.tsx", changeKind: "Modified", additions: 96, deletions: 41 },
      { path: "src/checkout/OrderSummary.tsx", changeKind: "Added", additions: 72, deletions: 0 },
      { path: "src/checkout/checkout.css", changeKind: "Modified", additions: 38, deletions: 22, uncommitted: true }
    ]
  }),
  laneOf({
    repositoryId: "repo-web",
    slug: "launch-brief",
    aheadBy: 1,
    files: [
      { path: "docs/launch-brief.md", changeKind: "Added", additions: 54, deletions: 0 },
      { path: "docs/assets/launch-hero.svg", changeKind: "Added", additions: 1, deletions: 0 }
    ]
  }),
  laneOf({
    repositoryId: "repo-api",
    slug: "healthcheck",
    aheadBy: 0,
    archived: true,
    files: []
  }),
  laneOf({
    repositoryId: "repo-web",
    slug: "search-filters",
    aheadBy: 2,
    archived: true,
    files: [{ path: "src/search/Filters.tsx", changeKind: "Modified", additions: 21, deletions: 8 }]
  })
];

export function radarFor(repositoryId: string) {
  // Archived lanes are merged or closed, so their branches no longer show on the Radar.
  const repositoryPath = repositories.find((entry) => entry.id === repositoryId)!.path;
  const repositoryLanes = lanes.filter((lane) => !lane.archivedAt && lane.worktreePath.startsWith(`${repositoryPath}/`));
  const overlaps =
    repositoryId === "repo-api"
      ? [
          {
            path: "src/http/client.ts",
            lanes: [
              { laneId: "branch:lf/oauth-refresh", laneName: "lf/oauth-refresh", changeKind: "Modified", committed: true, uncommitted: false },
              { laneId: "branch:lf/retry-policy", laneName: "lf/retry-policy", changeKind: "Modified", committed: true, uncommitted: false }
            ],
            risk: "High",
            summary: "Both lanes rewrite the request error path: retry-policy wraps provider errors that oauth-refresh still expects raw."
          },
          {
            path: "src/auth/errors.ts",
            lanes: [
              { laneId: "branch:lf/oauth-refresh", laneName: "lf/oauth-refresh", changeKind: "Modified", committed: true, uncommitted: false },
              { laneId: "branch:lf/retry-policy", laneName: "lf/retry-policy", changeKind: "Modified", committed: false, uncommitted: true }
            ],
            risk: "Low",
            summary: "Separate additions to the error list."
          }
        ]
      : [];
  return {
    repositoryId,
    baseBranch: "main",
    baseCommit,
    analyzedAt: minutesAgo(1),
    lanes: repositoryLanes,
    overlaps,
    error: null
  };
}

type Vendor = "ClaudeCode" | "Codex";

interface DemoAgent {
  id: string;
  vendor: Vendor;
  repositoryId: string;
  slug: string;
  title: string;
  status: "Running" | "Idle" | "Stopped";
  cost: number;
  minutesAgo: number;
  lastResponseSequence?: number;
  reviewedSequence?: number;
  archived?: boolean;
}

function agentOf(demo: DemoAgent) {
  const repository = repositories.find((entry) => entry.id === demo.repositoryId)!;
  return {
    id: demo.id,
    kind: "Managed",
    vendor: demo.vendor,
    repositoryId: demo.repositoryId,
    laneId: `branch:lf/${demo.slug}`,
    externalSessionId: `external-${demo.id}`,
    cwd: `${repository.path}/.laneforge/${demo.slug}`,
    mode: "acceptEdits",
    status: demo.status,
    title: demo.title,
    totalCostUsd: demo.cost,
    costEstimated: false,
    conciseResponses: false,
    compactCommandOutput: false,
    isLive: true,
    createdAt: minutesAgo(demo.minutesAgo + 40),
    updatedAt: minutesAgo(demo.minutesAgo),
    isConnected: false,
    queuedMessages: [],
    revision: 1,
    archivedAt: demo.archived ? daysAgo(2) : null,
    lastVerification: null,
    lastResponseSequence: demo.lastResponseSequence ?? null,
    reviewedSequence: demo.reviewedSequence ?? null
  };
}

export const agents = [
  agentOf({ id: "agent-oauth", vendor: "Codex", repositoryId: "repo-api", slug: "oauth-refresh", title: "Fix the OAuth refresh regression", status: "Running", cost: 14.2, minutesAgo: 1 }),
  agentOf({ id: "agent-retry", vendor: "ClaudeCode", repositoryId: "repo-api", slug: "retry-policy", title: "Harden HTTP retries", status: "Running", cost: 17.9, minutesAgo: 0 }),
  agentOf({
    id: "agent-limits",
    vendor: "ClaudeCode",
    repositoryId: "repo-api",
    slug: "rate-limits",
    title: "Add per-client rate limits",
    status: "Idle",
    cost: 8.1,
    minutesAgo: 6,
    lastResponseSequence: 7,
    reviewedSequence: 0
  }),
  agentOf({ id: "agent-checkout", vendor: "ClaudeCode", repositoryId: "repo-web", slug: "checkout-redesign", title: "Redesign the checkout summary", status: "Running", cost: 16.4, minutesAgo: 3 }),
  agentOf({ id: "agent-brief", vendor: "Codex", repositoryId: "repo-web", slug: "launch-brief", title: "Draft the launch brief and hero image", status: "Idle", cost: 9.6, minutesAgo: 14, lastResponseSequence: 9, reviewedSequence: 9 }),
  agentOf({ id: "agent-health", vendor: "Codex", repositoryId: "repo-api", slug: "healthcheck", title: "Add a readiness endpoint", status: "Stopped", cost: 9.2, minutesAgo: 2_900, archived: true }),
  agentOf({ id: "agent-search", vendor: "ClaudeCode", repositoryId: "repo-web", slug: "search-filters", title: "Try faceted search filters", status: "Stopped", cost: 6.2, minutesAgo: 3_100, archived: true })
];

const outcomes: Record<string, "Open" | "Merged" | "Abandoned"> = { "agent-health": "Merged", "agent-search": "Abandoned" };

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

const checkoutEdit = {
  file_path: "/Users/demo/code/web-app/.laneforge/checkout-redesign/src/checkout/OrderSummary.tsx",
  old_string: "  return <div className=\"summary\">{items.map(renderItem)}</div>;",
  new_string:
    "  return (\n    <section className=\"summary\" aria-label=\"Order summary\">\n      {items.map(renderItem)}\n      <SummaryTotals subtotal={subtotal} shipping={shipping} />\n    </section>\n  );"
};

const retryEdit = {
  file_path: "/Users/demo/code/api-gateway/.laneforge/retry-policy/src/http/retry.ts",
  old_string: "const delayMs = 500;",
  new_string: "const delayMs = Math.min(200 * 2 ** attempt, 5_000);\nconst jitterMs = Math.random() * delayMs * 0.2;"
};

export const events: Record<string, ReturnType<typeof event>[]> = {
  "agent-oauth": [
    event("agent-oauth", 1, 30, { kind: "Prompt", text: "Refresh tokens fail after the provider rotates them. Fix the regression and cover it with tests." }),
    ...tool("agent-oauth", 2, 28, "read", { path: "src/auth/token.ts" }, "export async function refreshSession(token) { … }"),
    event("agent-oauth", 4, 20, { kind: "Text", text: "The UTC normalization fix is ready and the targeted tests pass. I want to run the identity-provider integration tests next." }),
    event("agent-oauth", 5, 2, { kind: "Usage", usage: usage("gpt-5.6", 98_000, 258_000) })
  ],
  "agent-retry": [
    event("agent-retry", 1, 35, { kind: "Prompt", text: "Retries should back off exponentially and stop once the retry budget is spent." }),
    ...tool("agent-retry", 2, 30, "Grep", { pattern: "withRetry", path: "src", output_mode: "files_with_matches" }, "src/http/client.ts\nsrc/http/retry.ts"),
    ...tool("agent-retry", 4, 22, "Edit", retryEdit, "The file has been updated."),
    event("agent-retry", 6, 12, { kind: "Text", text: "Backoff now doubles from 200 ms up to 5 s with jitter. Running the HTTP tests." }),
    ...tool("agent-retry", 7, 2, "Bash", { command: "pnpm test tests/http", description: "Run HTTP tests" }, "✓ 41 passed (1.9s)"),
    event("agent-retry", 9, 0, { kind: "Usage", usage: usage("claude-sonnet-5-5", 74_000, 200_000) })
  ],
  "agent-limits": [
    event("agent-limits", 1, 40, { kind: "Prompt", text: "Add a per-client rate limit with a configurable burst." }),
    ...tool("agent-limits", 2, 30, "Write", { file_path: "/Users/demo/code/api-gateway/.laneforge/rate-limits/src/middleware/rate-limit.ts", content: "export function rateLimit() {}\n" }, "File created"),
    ...tool("agent-limits", 4, 20, "Bash", { command: "pnpm test", description: "Run the test suite" }, "✓ 212 passed (8.4s)"),
    event("agent-limits", 6, 7, { kind: "Usage", usage: usage("claude-sonnet-5-5", 52_000, 200_000) }),
    event("agent-limits", 7, 6, { kind: "Text", text: "Done. Clients get 60 requests per minute with a burst of 20, configurable in `limits.ts`. All 212 tests pass." })
  ],
  "agent-checkout": [
    event("agent-checkout", 1, 25, {
      kind: "Prompt",
      text: "Redesign the checkout summary: group items, show totals in a sticky card and keep it accessible."
    }),
    ...tool(
      "agent-checkout",
      2,
      22,
      "Grep",
      { pattern: "OrderSummary", path: "src", output_mode: "files_with_matches" },
      "src/checkout/CheckoutPage.tsx\nsrc/checkout/OrderSummary.tsx\nsrc/checkout/index.ts"
    ),
    ...tool("agent-checkout", 4, 18, "Read", { file_path: "/Users/demo/code/web-app/.laneforge/checkout-redesign/src/checkout/OrderSummary.tsx" }, "export function OrderSummary({ items }) {\n  return <div className=\"summary\">{items.map(renderItem)}</div>;\n}"),
    ...tool("agent-checkout", 6, 12, "Edit", checkoutEdit, "The file has been updated."),
    ...tool("agent-checkout", 8, 9, "Bash", { command: "pnpm test src/checkout", description: "Run checkout tests" }, "✓ 38 passed (2.1s)"),
    event("agent-checkout", 10, 3, { kind: "Text", text: "The summary is a labelled section with a sticky totals card, and the checkout tests pass. One layout choice is yours." }),
    event("agent-checkout", 11, 3, { kind: "Usage", usage: usage("claude-sonnet-5-5", 121_000, 200_000) })
  ],
  "agent-brief": [
    event("agent-brief", 1, 45, { kind: "Prompt", text: "Draft a one-page launch brief for lane-first workflows and generate a hero image for it." }),
    ...tool("agent-brief", 2, 40, "imageGeneration", {}, "Generated image", { status: "completed", revisedPrompt: "Abstract parallel lanes converging on a forge", failure: null }),
    ...tool("agent-brief", 4, 30, "fileChange", [], "Saved"),
    event("agent-brief", 6, 20, { kind: "Usage", usage: usage("gpt-5.6", 46_000, 258_000) }),
    event("agent-brief", 7, 15, { kind: "Text", text: "I wrote `docs/launch-brief.md` and saved the hero image next to it." }),
    event("agent-brief", 8, 15, { kind: "Text", text: "Both files are in Outputs." }),
    event("agent-brief", 9, 14, { kind: "Text", text: "Ready for review." })
  ]
};

function pending(id: string, sessionId: string, minutes: number, overrides: Record<string, unknown>) {
  return {
    id,
    sessionId,
    kind: "Approval",
    source: "Managed",
    status: "Open",
    title: "",
    detail: null,
    reason: null,
    toolName: null,
    toolUseId: null,
    toolInput: null,
    questions: [],
    canAllowForSession: true,
    isSubagent: false,
    createdAt: minutesAgo(minutes),
    resolvedAt: null,
    decision: null,
    ...overrides
  };
}

export const pendingInputs = [
  pending("pending-oauth", "agent-oauth", 1, {
    title: "Run the identity-provider integration tests?",
    detail: "dotnet test --filter OAuthRefresh",
    toolName: "commandExecution",
    toolInput: JSON.stringify({ command: "dotnet test --filter OAuthRefresh" })
  }),
  pending("pending-checkout", "agent-checkout", 3, {
    kind: "Question",
    title: "Choose the mobile checkout layout",
    toolName: "AskUserQuestion",
    canAllowForSession: false,
    questions: [
      {
        question: "Where should the totals card go on small screens?",
        header: "Mobile layout",
        multiSelect: false,
        options: [
          { label: "Sticky footer", description: "Totals and the pay button stay visible while scrolling." },
          { label: "Below the items", description: "Totals follow the item list, like the desktop card." }
        ]
      }
    ]
  })
];

export const media = [
  {
    id: "media-brief",
    sessionId: "agent-brief",
    kind: "File",
    sources: ["Written"],
    name: "launch-brief.md",
    mediaType: "text/markdown",
    sizeBytes: 2_310,
    path: "/Users/demo/code/web-app/.laneforge/launch-brief/docs/launch-brief.md",
    caption: null,
    eventSequence: 5,
    createdAt: minutesAgo(30),
    missing: false
  },
  {
    id: "media-hero",
    sessionId: "agent-brief",
    kind: "Image",
    sources: ["Generated"],
    name: "launch-hero.svg",
    mediaType: "image/svg+xml",
    sizeBytes: 18_400,
    path: "/Users/demo/code/web-app/.laneforge/launch-brief/docs/assets/launch-hero.svg",
    caption: "Abstract parallel lanes converging on a forge",
    eventSequence: 3,
    createdAt: minutesAgo(40),
    missing: false
  },
  {
    id: "media-wire",
    sessionId: "agent-brief",
    kind: "Image",
    sources: ["Generated"],
    name: "lanes-diagram.svg",
    mediaType: "image/svg+xml",
    sizeBytes: 9_800,
    path: "/Users/demo/code/web-app/.laneforge/launch-brief/docs/assets/lanes-diagram.svg",
    caption: "Lanes from prompt to merge",
    eventSequence: 3,
    createdAt: minutesAgo(41),
    missing: false
  }
];

export const mediaContent: Record<string, { type: string; body: string }> = {
  "media-brief": {
    type: "text/markdown",
    body: [
      "# Lane-first agent workflows",
      "",
      "Every piece of agent work now starts in a lane: its own branch and worktree, next to the others.",
      "",
      "## What ships",
      "",
      "- **Cockpit** shows one card per active lane across every repository.",
      "- **Radar** flags lanes that change the same files before their branches collide.",
      "- **Needs you** collects approvals and questions from every agent in one place.",
      "- **Outputs** lists the images and files an agent produced, with a preview.",
      "",
      "## Delivery",
      "",
      "1. Merge the lane once its diff and tests are green.",
      "2. Archive or delete the lane; spend stays in Costs.",
      ""
    ].join("\n")
  },
  "media-hero": {
    type: "image/svg+xml",
    body: `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1200 675"><defs><linearGradient id="g" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#1c1917"/><stop offset="1" stop-color="#44291a"/></linearGradient><linearGradient id="l" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#f59e0b" stop-opacity="0.15"/><stop offset="1" stop-color="#f59e0b"/></linearGradient></defs><rect width="1200" height="675" fill="url(#g)"/>${[0, 1, 2, 3, 4]
      .map((index) => `<path d="M0 ${120 + index * 110} C 400 ${120 + index * 110}, 650 337, 960 337" stroke="url(#l)" stroke-width="${10 - index}" fill="none"/>`)
      .join("")}<circle cx="980" cy="337" r="56" fill="#f59e0b"/><circle cx="980" cy="337" r="90" fill="none" stroke="#f59e0b" stroke-opacity="0.4" stroke-width="4"/></svg>`
  },
  "media-wire": {
    type: "image/svg+xml",
    body: `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1200 675"><rect width="1200" height="675" fill="#f5f5f4"/>${["Prompt", "Lane", "Diff", "Merge"]
      .map(
        (label, index) =>
          `<rect x="${80 + index * 280}" y="287" width="200" height="100" rx="16" fill="#fff" stroke="#d6d3d1" stroke-width="3"/><text x="${180 + index * 280}" y="348" font-family="sans-serif" font-size="32" text-anchor="middle" fill="#292524">${label}</text>`
      )
      .join("")}</svg>`
  }
};

export const usageLimits = {
  providers: [
    {
      provider: "ClaudeCode",
      state: "Available",
      plan: "Max",
      windows: [
        { id: "session", kind: "Session", label: "5-hour window", usedPercent: 42, resetsAt: "2026-12-11T17:00:00Z", windowMinutes: 300 },
        { id: "weekly", kind: "Weekly", label: "Weekly", usedPercent: 31, resetsAt: "2026-12-15T08:00:00Z", windowMinutes: 10080 },
        { id: "weekly-opus", kind: "WeeklyModel", label: "Weekly · Opus", usedPercent: 18, resetsAt: "2026-12-15T08:00:00Z", windowMinutes: 10080 }
      ],
      credits: null,
      limitReached: false,
      fetchedAt: minutesAgo(1),
      refreshedAt: minutesAgo(1),
      message: null
    },
    {
      provider: "Codex",
      state: "Available",
      plan: "Pro",
      windows: [
        { id: "session", kind: "Session", label: "5-hour window", usedPercent: 27, resetsAt: "2026-12-11T18:10:00Z", windowMinutes: 300 },
        { id: "weekly", kind: "Weekly", label: "Weekly", usedPercent: 54, resetsAt: "2026-12-14T09:00:00Z", windowMinutes: 10080 }
      ],
      credits: { hasCredits: true, unlimited: false, balance: "120" },
      limitReached: false,
      fetchedAt: minutesAgo(1),
      refreshedAt: minutesAgo(1),
      message: null
    }
  ]
};

function bucket(key: string, label: string, costUsd: number, sessions: number, extra: Record<string, unknown> = {}) {
  return { key, label, costUsd, estimatedUsd: 0, tokens: Math.round(costUsd * 410_000), sessions, codexCredits: null, ...extra };
}

const dailySpend = [9.4, 12.1, 7.8, 13.6, 10.9, 15.2, 12.6];

export const costSummary = {
  from: daysAgo(7),
  to: now,
  codexCredits: null,
  totalUsd: 81.6,
  estimatedUsd: 0,
  tokens: 33_400_000,
  cachedInputTokens: 24_100_000,
  unpricedTokens: 0,
  unpricedModels: [],
  pricesAsOf: "2026-12-01",
  days: dailySpend.map((cost, index) => bucket(daysAgo(6 - index).slice(0, 10), daysAgo(6 - index).slice(0, 10), cost, 3 + (index % 3))),
  repositories: [bucket("repo-api", "api-gateway", 49.4, 4), bucket("repo-web", "web-app", 32.2, 3)],
  lanes: agents.map((agent) =>
    bucket(`${agent.repositoryId}:${agent.laneId}`, agent.laneId.replace("branch:", ""), agent.totalCostUsd, 1, {
      yield: outcomes[agent.id] === "Abandoned" ? "Abandoned" : "Productive"
    })
  ),
  models: [bucket("claude-sonnet-5-5", "Claude Sonnet 5.5", 42.4, 4), bucket("gpt-5.6", "GPT-5.6", 33.0, 3), bucket("claude-haiku-5-5", "Claude Haiku 5.5", 6.2, 1)],
  agents: agents.map((agent) => bucket(agent.id, agent.title, agent.totalCostUsd, 1)),
  insights: [
    {
      kind: "retry-loop",
      severity: "High",
      agentId: "agent-retry",
      agentTitle: "Harden HTTP retries",
      title: "Repeated test retries after the same failure",
      detail: "4 reruns of tests/http with no code change in between",
      savingsUsd: 3.4,
      measured: true,
      setting: null
    },
    {
      kind: "verbose-output",
      severity: "Medium",
      agentId: null,
      agentTitle: null,
      title: "Long command output fills the context",
      detail: "Test and build logs average 9k tokens per run; compact output keeps the failures",
      savingsUsd: 5.8,
      measured: false,
      setting: "CompactCommandOutput"
    },
    {
      kind: "long-answers",
      severity: "Medium",
      agentId: null,
      agentTitle: null,
      title: "Answers repeat the plan before every step",
      detail: "Concise responses cut output tokens on routine turns",
      savingsUsd: 4.1,
      measured: false,
      setting: "ConciseResponses"
    },
    {
      kind: "large-context",
      severity: "Medium",
      agentId: "agent-checkout",
      agentTitle: "Redesign the checkout summary",
      title: "Context is 60% full after the first hour",
      detail: "Start a fresh session for the mobile layout instead of continuing this one",
      savingsUsd: 2.2,
      measured: false,
      setting: null
    }
  ],
  budgets: [
    { period: "Week", limitUsd: 120, spentUsd: 81.6, projectedUsd: 104.3, state: "Under", periodStart: daysAgo(4), periodEnd: daysAgo(-3) }
  ],
  budgetSettings: { dailyUsd: null, weeklyUsd: 120, monthlyUsd: null, perAgentUsd: null, warnAtPercent: 80, atLimit: "WarnOnly" },
  optimizations: [
    { vendor: "ClaudeCode", model: "claude-sonnet-5-5", standardSamples: 412, standardOutputTokens: 1_840, conciseSamples: 128, conciseOutputTokens: 1_210, optimizedSamples: 96, optimizedOutputTokens: 1_050 },
    { vendor: "Codex", model: "gpt-5.6", standardSamples: 305, standardOutputTokens: 2_260, conciseSamples: 84, conciseOutputTokens: 1_620, optimizedSamples: 0, optimizedOutputTokens: null }
  ],
  yield: { productiveUsd: 75.4, revertedUsd: 0, abandonedUsd: 6.2, ambiguousUsd: 0 },
  sessions: agents.map((agent) => ({
    agentId: agent.id,
    title: agent.title,
    repositoryId: agent.repositoryId,
    vendor: agent.vendor,
    model: agent.vendor === "Codex" ? "gpt-5.6" : agent.id === "agent-search" ? "claude-haiku-5-5" : "claude-sonnet-5-5",
    tokens: Math.round(agent.totalCostUsd * 410_000),
    costUsd: agent.totalCostUsd,
    outcome: outcomes[agent.id] ?? "Open"
  })),
  previous: { from: daysAgo(14), to: daysAgo(7), totalUsd: 96.4, tokens: 39_800_000 },
  retryCostUsd: 2.3,
  oneShotEditRate: 0.82
};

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
    "// Revoke the whole token family.",
    "export async function revoke(id: SessionId) {",
    "  await tokens.revokeFamily(id);",
    "  await sessions.remove(id);",
    "}",
    ""
  ].join("\n")
};

export const history = {
  commits: [
    { sha: commitSha("rotation"), subject: "Add token rotation", author: "Codex", committedAt: minutesAgo(24), files: [{ path: "src/auth/token.ts", changeKind: "Modified" }] },
    { sha: commitSha("replay"), subject: "Cover replay rejection", author: "Codex", committedAt: minutesAgo(18), files: [{ path: "src/auth/refresh.ts", changeKind: "Added" }] },
    { sha: commitSha("metrics"), subject: "Emit refresh metrics", author: "Codex", committedAt: minutesAgo(12), files: [{ path: "src/telemetry/auth.ts", changeKind: "Modified" }] }
  ],
  stashes: []
};
