import { useEffect } from "react";
import { ApiError } from "../../api/apiError";
import { formatProblem, t } from "@/i18n";
import type { UsageLimitsSnapshot } from "../../api/types/usageLimits";
import { createStore, useStore } from "../../state/createStore";
import { hostStore, requireClient } from "../../state/stores";
import { catalogAgents } from "../agentCatalog/agentCatalogStore";

interface UsageLimitsState {
  agents: UsageLimitsSnapshot[];
  loaded: boolean;
  loading: boolean;
  error: string | null;
  refreshing: string[];
}

export const initialUsageLimitsState: UsageLimitsState = { agents: [], loaded: false, loading: false, error: null, refreshing: [] };

export const usageLimitsStore = createStore<UsageLimitsState>(initialUsageLimitsState);

let pending: Promise<void> | null = null;

export function usageLimitsProblem(error: unknown, fallback: string): string {
  if (error instanceof ApiError) {
    return formatProblem(error);
  }

  return error instanceof Error ? error.message : fallback;
}

function catalogOrder(agentId: string): number {
  const index = catalogAgents().findIndex((agent) => agent.agentId === agentId);
  return index < 0 ? Number.MAX_SAFE_INTEGER : index;
}

function isOlder(update: UsageLimitsSnapshot, known: UsageLimitsSnapshot | undefined): boolean {
  return !!known?.fetchedAt && !!update.fetchedAt && Date.parse(update.fetchedAt) < Date.parse(known.fetchedAt);
}

function merge(current: UsageLimitsSnapshot[], updates: UsageLimitsSnapshot[]): UsageLimitsSnapshot[] {
  const byAgent = new Map(current.map((snapshot) => [snapshot.agentId, snapshot]));
  updates.filter((snapshot) => !isOlder(snapshot, byAgent.get(snapshot.agentId))).forEach((snapshot) => byAgent.set(snapshot.agentId, snapshot));
  return [...byAgent.values()].sort(
    (left, right) => catalogOrder(left.agentId) - catalogOrder(right.agentId) || left.agentId.localeCompare(right.agentId)
  );
}

function limitedAgents(): string[] {
  return catalogAgents().filter((agent) => agent.hasUsageLimits).map((agent) => agent.agentId);
}

export function loadUsageLimits(): Promise<void> {
  if (pending) {
    return pending;
  }

  usageLimitsStore.set((current) => ({ ...current, loading: true }));
  const request = (async () => {
    try {
      const response = await requireClient().getUsageLimits();
      usageLimitsStore.set((current) => ({
        ...current,
        agents: merge(current.agents, response.agents),
        loaded: true,
        loading: false,
        error: null
      }));
    } catch (error) {
      usageLimitsStore.set((current) => ({
        ...current,
        loading: false,
        error: usageLimitsProblem(error, t("usageLimits.loadFailed"))
      }));
    } finally {
      pending = null;
    }
  })();
  pending = request;
  return request;
}

function ensureUsageLimits(): void {
  const state = usageLimitsStore.get();
  if (!state.loaded && !state.loading) {
    void loadUsageLimits();
  }
}

export async function refreshUsageLimits(agentId?: string): Promise<void> {
  const targets = agentId ? [agentId] : [...new Set([...limitedAgents(), ...usageLimitsStore.get().agents.map((snapshot) => snapshot.agentId)])];
  usageLimitsStore.set((current) => ({ ...current, refreshing: [...new Set([...current.refreshing, ...targets])] }));
  try {
    const response = await requireClient().refreshUsageLimits(agentId);
    usageLimitsStore.set((current) => ({ ...current, agents: merge(current.agents, response.agents), loaded: true, error: null }));
  } finally {
    usageLimitsStore.set((current) => ({ ...current, refreshing: current.refreshing.filter((candidate) => !targets.includes(candidate)) }));
  }
}

export function storeUsageLimitsSnapshot(snapshot: UsageLimitsSnapshot): void {
  usageLimitsStore.set((current) => ({ ...current, agents: merge(current.agents, [snapshot]) }));
}

export function snapshotFor(state: UsageLimitsState, agentId: string): UsageLimitsSnapshot | null {
  return state.agents.find((snapshot) => snapshot.agentId === agentId) ?? null;
}

export function useUsageLimits(): UsageLimitsState {
  const state = useStore(usageLimitsStore);
  const connected = useStore(hostStore).kind === "connected";

  useEffect(() => {
    if (connected) {
      ensureUsageLimits();
    }
  }, [connected]);

  return state;
}
