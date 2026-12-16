export type CostInsightSeverity = "Low" | "Medium" | "High";

export type BudgetPeriod = "Day" | "Week" | "Month";

export type BudgetState = "Under" | "Warn" | "Over";

export type BudgetLimitAction = "Warn" | "Block" | "Stop";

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
  label: string | null;
  costUsd: number;
  estimatedUsd: number;
  tokens: number;
  sessions: number;
  codexCredits: number | null;
  yield?: LaneYield | null;
  removed?: boolean;
}

export interface CostInsight {
  kind: string;
  severity: CostInsightSeverity;
  agentId: string | null;
  agentTitle: string | null;
  title: string;
  detail: string;
  values: Record<string, string>;
  savingsUsd: number | null;
  measured: boolean;
  setting?: CostInsightSetting | null;
}

export interface BudgetStatus {
  period: BudgetPeriod;
  limitUsd: number;
  atLimit: BudgetLimitAction;
  spentUsd: number;
  projectedUsd: number;
  state: BudgetState;
  periodStart: string;
  periodEnd: string;
}

export interface BudgetSettings {
  dailyUsd: number | null;
  dailyAtLimit: BudgetLimitAction;
  weeklyUsd: number | null;
  weeklyAtLimit: BudgetLimitAction;
  monthlyUsd: number | null;
  monthlyAtLimit: BudgetLimitAction;
  perAgentUsd: number | null;
  perAgentAtLimit: BudgetLimitAction;
  warnAtPercent: number;
}

export interface UpdateBudgetsRequest {
  dailyUsd: number | null;
  dailyAtLimit?: BudgetLimitAction | null;
  weeklyUsd: number | null;
  weeklyAtLimit?: BudgetLimitAction | null;
  monthlyUsd: number | null;
  monthlyAtLimit?: BudgetLimitAction | null;
  perAgentUsd: number | null;
  perAgentAtLimit?: BudgetLimitAction | null;
  warnAtPercent?: number | null;
}

export interface BudgetReached {
  sessionId: string;
  laneId: string;
  period: BudgetPeriod | null;
  limitUsd: number;
  spentUsd: number;
  state: BudgetState;
  atLimit: BudgetLimitAction;
}

export interface CostSession {
  agentId: string;
  title: string | null;
  repositoryId: string | null;
  agent: string;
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
  agent: string;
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
  budgetSettings: BudgetSettings;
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
  agent?: string | null;
}
