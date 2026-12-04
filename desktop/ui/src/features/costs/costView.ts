import type { AgentSession, AgentVendor } from "../../api/types/agents";
import type { BudgetPeriod, BudgetStatus, CostSessionOutcome, CostSummary } from "../../api/types/costs";
import type { Repository } from "../../api/types/repositories";
import { vendorLabel } from "../../lib/format";
import type { CostPeriod } from "./costPeriods";

export interface SessionCostRow {
  id: string;
  title: string;
  vendor: AgentVendor | null;
  model: string | null;
  repository: string;
  tokens: number;
  costUsd: number;
  estimated: boolean;
  outcome: CostSessionOutcome;
}

export interface ShareRow {
  name: string;
  costUsd: number;
  share: number;
}

export interface RepositoryCostGroup {
  name: string;
  costUsd: number;
  rows: SessionCostRow[];
}

const budgetPeriods: Record<CostPeriod, BudgetPeriod> = { today: "Day", week: "Week", "30d": "Month", month: "Month" };

export function budgetFor(summary: CostSummary, period: CostPeriod): BudgetStatus | null {
  return summary.budgets.find((budget) => budget.period === budgetPeriods[period]) ?? null;
}

export function shares(buckets: { name: string; costUsd: number }[]): ShareRow[] {
  const merged = new Map<string, number>();
  for (const bucket of buckets) {
    merged.set(bucket.name, (merged.get(bucket.name) ?? 0) + bucket.costUsd);
  }

  const total = [...merged.values()].reduce((sum, value) => sum + value, 0);
  return [...merged]
    .map(([name, costUsd]) => ({ name, costUsd, share: total > 0 ? Math.round((costUsd / total) * 100) : 0 }))
    .filter((row) => row.costUsd > 0)
    .sort((left, right) => right.costUsd - left.costUsd);
}

export function sessionRows(summary: CostSummary, sessions: Record<string, AgentSession>, repositories: Repository[]): SessionCostRow[] {
  const names = new Map(repositories.map((repository) => [repository.id, repository.name]));
  const estimated = new Map(summary.agents.map((bucket) => [bucket.key, bucket.estimatedUsd > 0]));
  if (summary.sessions) {
    return summary.sessions
      .filter((row) => row.costUsd > 0 || row.tokens > 0)
      .map((row) => ({
        id: row.agentId,
        title: row.title,
        vendor: row.vendor,
        model: row.model,
        repository: (row.repositoryId ? names.get(row.repositoryId) : null) ?? "Other",
        tokens: row.tokens,
        costUsd: row.costUsd,
        estimated: estimated.get(row.agentId) ?? false,
        outcome: row.outcome
      }));
  }

  return summary.agents
    .filter((bucket) => bucket.costUsd > 0 || bucket.tokens > 0)
    .map((bucket) => {
      const session = sessions[bucket.key];
      return {
        id: bucket.key,
        title: bucket.label,
        vendor: session?.vendor ?? null,
        model: null,
        repository: (session?.repositoryId ? names.get(session.repositoryId) : null) ?? "Other",
        tokens: bucket.tokens,
        costUsd: bucket.costUsd,
        estimated: bucket.estimatedUsd > 0,
        outcome: "Open" as const
      };
    });
}

export function groupByRepository(rows: SessionCostRow[]): RepositoryCostGroup[] {
  const groups = new Map<string, SessionCostRow[]>();
  for (const row of rows) {
    groups.set(row.repository, [...(groups.get(row.repository) ?? []), row]);
  }

  return [...groups]
    .map(([name, items]) => ({
      name,
      costUsd: items.reduce((sum, row) => sum + row.costUsd, 0),
      rows: [...items].sort((left, right) => right.costUsd - left.costUsd)
    }))
    .sort((left, right) => right.costUsd - left.costUsd);
}

export function vendorShares(rows: SessionCostRow[]): ShareRow[] {
  return shares(rows.map((row) => ({ name: row.vendor ? vendorLabel(row.vendor).replace(" Code", "") : "Other", costUsd: row.costUsd })));
}

export function potentialSavings(summary: CostSummary): number {
  return summary.insights.reduce((sum, insight) => sum + (insight.savingsUsd ?? 0), 0);
}

export function percentChange(current: number, previous: number | null | undefined): number | null {
  return previous && previous > 0 ? Math.round(((current - previous) / previous) * 100) : null;
}
