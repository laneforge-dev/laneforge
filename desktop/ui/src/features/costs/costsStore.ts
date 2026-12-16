import type { CostSummary, UpdateBudgetsRequest } from "../../api/types/costs";
import { createStore } from "../../state/createStore";
import { requireClient } from "../../state/stores";
import { costQuery, type CostPeriod } from "./costPeriods";

export type AgentFilter = string;

export const allAgents = "all";

export interface CostsState {
  period: CostPeriod;
  agent: AgentFilter;
  summary: CostSummary | null;
  loading: boolean;
  error: string | null;
}

export const costsStore = createStore<CostsState>({ period: "week", agent: allAgents, summary: null, loading: false, error: null });

let pending: Promise<void> | null = null;

export async function loadCosts(period: CostPeriod = costsStore.get().period, agent: AgentFilter = costsStore.get().agent): Promise<void> {
  costsStore.set((current) => ({ ...current, period, agent, loading: true }));
  const request = (async () => {
    try {
      const summary = await requireClient().getCosts({ ...costQuery(period), agent: agent === allAgents ? null : agent });
      const current = costsStore.get();
      if (current.period === period && current.agent === agent) {
        costsStore.set((state) => ({ ...state, summary, loading: false, error: null }));
      }
    } catch (error) {
      costsStore.set((current) => ({
        ...current,
        loading: false,
        error: error instanceof Error ? error.message : "Costs could not be loaded."
      }));
    }
  })();
  pending = request;
  await request;
  if (pending === request) {
    pending = null;
  }
}

export async function saveBudgets(budgets: UpdateBudgetsRequest): Promise<void> {
  const saved = await requireClient().updateBudgets(budgets);
  costsStore.set((current) =>
    current.summary ? { ...current, summary: { ...current.summary, budgetSettings: saved } } : current
  );
  void loadCosts();
}

export async function applyInsight(kind: string): Promise<void> {
  await requireClient().applyCostInsight(kind);
  void loadCosts();
}
