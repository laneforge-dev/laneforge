import type { AgentSession, AgentVendor } from "../../api/types/agents";
import type { BudgetPeriod, BudgetStatus, CostSessionOutcome, CostSummary } from "../../api/types/costs";
import type { Repository } from "../../api/types/repositories";
import { vendorLabel } from "../../lib/format";
import type { LaneEntry } from "../repositories/laneModel";
import type { CostPeriod } from "./costPeriods";

export interface RunCost {
  id: string;
  lane: LaneEntry;
  vendor: AgentVendor | null;
  model: string | null;
  tokens: number;
  costUsd: number;
  estimated: boolean;
  outcome: CostSessionOutcome;
}

export interface LaneCostRow {
  key: string;
  deleted: boolean;
  repositoryId: string;
  laneId: string;
  name: string;
  vendors: AgentVendor[];
  model: string | null;
  runs: number;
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
  id: string;
  name: string;
  costUsd: number;
  lanes: LaneCostRow[];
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

export const deletedLanesId = "deleted";

function deletedLanes(repositoryId: string): LaneEntry {
  return {
    repositoryId,
    repositoryName: "",
    id: deletedLanesId,
    name: "Deleted lanes",
    branch: null,
    isMain: false,
    radarLane: null,
    runs: [],
    status: "idle",
    archived: false
  };
}

export function runCosts(summary: CostSummary, sessions: Record<string, AgentSession>, lanes: Map<string, LaneEntry>): RunCost[] {
  const estimated = new Map(summary.agents.map((bucket) => [bucket.key, bucket.estimatedUsd > 0]));
  const deleted = new Map(
    (summary.sessions ?? []).flatMap((row) => (row.deleted && row.repositoryId ? [[row.agentId, deletedLanes(row.repositoryId)] as const] : []))
  );
  const runs: Omit<RunCost, "lane">[] = summary.sessions
    ? summary.sessions.map((row) => ({
        id: row.agentId,
        vendor: row.vendor,
        model: row.model,
        tokens: row.tokens,
        costUsd: row.costUsd,
        estimated: estimated.get(row.agentId) ?? false,
        outcome: row.outcome
      }))
    : summary.agents.map((bucket) => ({
        id: bucket.key,
        vendor: sessions[bucket.key]?.vendor ?? null,
        model: null,
        tokens: bucket.tokens,
        costUsd: bucket.costUsd,
        estimated: bucket.estimatedUsd > 0,
        outcome: "Open" as const
      }));

  return runs.flatMap((run) => {
    const lane = lanes.get(run.id) ?? deleted.get(run.id);
    return lane && (run.costUsd > 0 || run.tokens > 0) ? [{ ...run, lane }] : [];
  });
}

function laneOutcome(runs: RunCost[]): CostSessionOutcome {
  if (runs.some((run) => run.outcome === "Merged")) {
    return "Merged";
  }

  return runs.every((run) => run.outcome === "Abandoned") ? "Abandoned" : "Open";
}

function laneCost(key: string, runs: RunCost[]): LaneCostRow {
  const byCost = [...runs].sort((left, right) => right.costUsd - left.costUsd);
  const lane = runs[0].lane;
  return {
    key,
    deleted: lane.id === deletedLanesId,
    repositoryId: lane.repositoryId,
    laneId: lane.id,
    name: lane.name,
    vendors: [...new Set(runs.flatMap((run) => (run.vendor ? [run.vendor] : [])))],
    model: byCost.find((run) => run.model)?.model ?? null,
    runs: runs.length,
    tokens: runs.reduce((sum, run) => sum + run.tokens, 0),
    costUsd: runs.reduce((sum, run) => sum + run.costUsd, 0),
    estimated: runs.some((run) => run.estimated),
    outcome: laneOutcome(runs)
  };
}

export function laneCostRows(runs: RunCost[]): LaneCostRow[] {
  const byLane = new Map<string, RunCost[]>();
  for (const run of runs) {
    const key = `${run.lane.repositoryId}:${run.lane.id}`;
    byLane.set(key, [...(byLane.get(key) ?? []), run]);
  }

  return [...byLane].map(([key, items]) => laneCost(key, items));
}

export function groupByRepository(rows: LaneCostRow[], repositories: Repository[]): RepositoryCostGroup[] {
  const names = new Map(repositories.map((repository) => [repository.id, repository.name]));
  const groups = new Map<string, LaneCostRow[]>();
  for (const row of rows) {
    groups.set(row.repositoryId, [...(groups.get(row.repositoryId) ?? []), row]);
  }

  return [...groups]
    .map(([id, lanes]) => ({
      id,
      name: names.get(id) ?? id,
      costUsd: lanes.reduce((sum, row) => sum + row.costUsd, 0),
      lanes: [...lanes].sort((left, right) => right.costUsd - left.costUsd || left.name.localeCompare(right.name))
    }))
    .sort((left, right) => right.costUsd - left.costUsd || left.name.localeCompare(right.name));
}

export function repositoryShares(groups: RepositoryCostGroup[]): ShareRow[] {
  return shares(groups.map((group) => ({ name: group.name, costUsd: group.costUsd })));
}

export function vendorShares(rows: RunCost[]): ShareRow[] {
  return shares(rows.map((row) => ({ name: row.vendor ? vendorLabel(row.vendor).replace(" Code", "") : "Other", costUsd: row.costUsd })));
}

export function potentialSavings(summary: CostSummary): number {
  return summary.insights.reduce((sum, insight) => sum + (insight.savingsUsd ?? 0), 0);
}

export function percentChange(current: number, previous: number | null | undefined): number | null {
  return previous && previous > 0 ? Math.round(((current - previous) / previous) * 100) : null;
}
