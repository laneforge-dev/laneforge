import type { CostBucket, CostSummary } from "../../api/types/costs";

export function bucket(overrides: Partial<CostBucket> = {}): CostBucket {
  return { key: "k", label: "Label", costUsd: 1, estimatedUsd: 0, tokens: 1000, sessions: 1, codexCredits: null, ...overrides };
}

export function costSummary(overrides: Partial<CostSummary> = {}): CostSummary {
  return {
    from: "2026-11-19T00:00:00Z",
    to: "2026-11-25T12:00:00Z",
    codexCredits: null,
    totalUsd: 4.5,
    estimatedUsd: 1.5,
    tokens: 2_000_000,
    cachedInputTokens: 1_200_000,
    unpricedTokens: 0,
    unpricedModels: [],
    pricesAsOf: "2026-11-03",
    days: [bucket({ key: "2026-11-24", costUsd: 3, estimatedUsd: 1 }), bucket({ key: "2026-11-25", costUsd: 1.5, estimatedUsd: 0.5 })],
    repositories: [bucket({ key: "repo-1", label: "shop", costUsd: 4.5 })],
    lanes: [bucket({ key: "lane-1", label: "login", costUsd: 3 }), bucket({ key: "none", label: "No lane", costUsd: 1.5 })],
    models: [bucket({ key: "claude-sonnet-5-5", label: "claude-sonnet-5-5", costUsd: 3 })],
    agents: [bucket({ key: "agent-1", label: "Refactor login", costUsd: 3, estimatedUsd: 1 })],
    insights: [
      {
        kind: "rereads",
        severity: "Medium",
        agentId: "agent-1",
        agentTitle: "Refactor login",
        title: "Re-reads the same files",
        detail: "Read app.ts 7 times, 6 extra reads in total.",
        savingsUsd: 0.12,
        measured: false,
        values: {}
      }
    ],
    budgets: [],
    optimizations: [],
    yield: { productiveUsd: 0, revertedUsd: 0, abandonedUsd: 0, ambiguousUsd: 4.5 },
    budgetSettings: {
      dailyUsd: null,
      dailyAtLimit: "Warn",
      weeklyUsd: null,
      weeklyAtLimit: "Warn",
      monthlyUsd: null,
      monthlyAtLimit: "Warn",
      perAgentUsd: null,
      perAgentAtLimit: "Stop",
      warnAtPercent: 80
    },
    ...overrides
  };
}
