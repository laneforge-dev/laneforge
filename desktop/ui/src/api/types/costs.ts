import type { AgentVendor } from "./agents";

export type CostInsightSeverity = "Low" | "Medium" | "High";

export type BudgetPeriod = "Day" | "Week" | "Month";

export type BudgetState = "Under" | "Warn" | "Over";

export type BudgetLimitAction = "WarnOnly" | "BlockNewAgents";

export type CostInsightSetting = "ConciseResponses" | "CompactCommandOutput";

export type CostSessionOutcome = "Open" | "Merged" | "Abandoned";

export type LaneYield = "Productive" | "Reverted" | "Abandoned" | "Ambiguous" | "Mixed";

export interface CostYieldTotals {
  productiveUsd: number;
  revertedUsd: number;
  abandonedUsd: number;
  ambiguousUsd: number;
}

export interface CostBucket {
  key: string;
  label: string;
  costUsd: number;
  estimatedUsd: number;
  tokens: number;
  sessions: number;
  codexCredits: number | null;
  yield?: LaneYield | null;
}

export interface CostInsight {
  kind: string;
  severity: CostInsightSeverity;
  agentId: string | null;
  agentTitle: string | null;
  title: string;
  detail: string;
  savingsUsd: number | null;
  measured: boolean;
  setting?: CostInsightSetting | null;
}

export interface BudgetStatus {
  period: BudgetPeriod;
  limitUsd: number;
  spentUsd: number;
  projectedUsd: number;
  state: BudgetState;
  periodStart: string;
  periodEnd: string;
}

export interface BudgetSettings {
  dailyUsd: number | null;
  weeklyUsd: number | null;
  monthlyUsd: number | null;
  perAgentUsd: number | null;
}

export interface BudgetConfiguration extends BudgetSettings {
  warnAtPercent?: number;
  atLimit?: BudgetLimitAction;
}

export interface UpdateBudgetsRequest {
  dailyUsd: number | null;
  weeklyUsd: number | null;
  monthlyUsd: number | null;
  perAgentUsd: number | null;
  warnAtPercent?: number | null;
  atLimit?: BudgetLimitAction | null;
}

export interface CostSession {
  agentId: string;
  title: string;
  repositoryId: string | null;
  vendor: AgentVendor;
  model: string | null;
  tokens: number;
  costUsd: number;
  outcome: CostSessionOutcome;
  deleted?: boolean;
}

export interface CostPeriodTotals {
  from: string;
  to: string;
  totalUsd: number;
  tokens: number;
}

export interface OptimizationComparison {
  vendor: AgentVendor;
  model: string;
  standardSamples: number;
  standardOutputTokens: number | null;
  conciseSamples: number;
  conciseOutputTokens: number;
  optimizedSamples: number;
  optimizedOutputTokens: number | null;
}

export interface CostSummary {
  from: string;
  to: string;
  codexCredits: number | null;
  totalUsd: number;
  estimatedUsd: number;
  tokens: number;
  cachedInputTokens: number;
  unpricedTokens: number;
  unpricedModels: string[];
  pricesAsOf: string | null;
  days: CostBucket[];
  repositories: CostBucket[];
  lanes: CostBucket[];
  models: CostBucket[];
  agents: CostBucket[];
  insights: CostInsight[];
  budgets: BudgetStatus[];
  budgetSettings: BudgetConfiguration;
  optimizations: OptimizationComparison[];
  yield: CostYieldTotals;
  hours?: CostBucket[];
  sessions?: CostSession[];
  previous?: CostPeriodTotals;
  retryCostUsd?: number;
  oneShotEditRate?: number | null;
}

export interface CostQuery {
  from: string;
  to: string;
  tzOffset: number;
  repositoryId?: string | null;
  vendor?: AgentVendor | null;
}
