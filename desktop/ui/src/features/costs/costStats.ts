import type { AgentEvent, AgentUsage } from "../../api/types/agents";
import type { BudgetPeriod, BudgetStatus, CostBucket, CostSummary } from "../../api/types/costs";

export interface DayBar {
  day: string;
  costUsd: number;
  estimatedUsd: number;
}

export function dayBars(summary: CostSummary, days: string[]): DayBar[] {
  const byDay = new Map(summary.days.map((bucket) => [bucket.key, bucket]));
  return days.map((day) => {
    const bucket = byDay.get(day);
    return { day, costUsd: bucket?.costUsd ?? 0, estimatedUsd: bucket?.estimatedUsd ?? 0 };
  });
}

export function cacheShare(summary: CostSummary): number {
  return summary.tokens > 0 ? summary.cachedInputTokens / summary.tokens : 0;
}

export function topBuckets(buckets: CostBucket[], limit: number): CostBucket[] {
  return buckets.filter((bucket) => bucket.costUsd > 0 || bucket.tokens > 0).slice(0, limit);
}

export function budgetLabel(period: BudgetPeriod): string {
  switch (period) {
    case "Day":
      return "Today";
    case "Week":
      return "This week";
    case "Month":
      return "This month";
  }
}

export function budgetShare(status: BudgetStatus): number {
  return status.limitUsd > 0 ? Math.min(1, status.spentUsd / status.limitUsd) : 0;
}

export function worstBudget(budgets: BudgetStatus[]): BudgetStatus | null {
  const rank = { Under: 0, Warn: 1, Over: 2 } as const;
  return budgets.reduce<BudgetStatus | null>(
    (worst, status) => (!worst || rank[status.state] > rank[worst.state] ? status : worst),
    null
  );
}

export function latestUsage(events: AgentEvent[]): AgentUsage | null {
  for (let index = events.length - 1; index >= 0; index -= 1) {
    const usage = events[index].usage;
    if (usage && usage.contextTokens !== null && usage.contextWindow) {
      return usage;
    }
  }

  return null;
}

export function contextShare(usage: AgentUsage | null): number | null {
  return usage?.contextTokens != null && usage.contextWindow ? Math.min(1, usage.contextTokens / usage.contextWindow) : null;
}
