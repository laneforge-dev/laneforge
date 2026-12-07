import { useEffect } from "react";
import type { AgentVendor } from "../../api/types/agents";
import type { UsageLimitsSnapshot } from "../../api/types/usageLimits";
import { createStore, useStore } from "../../state/createStore";
import { hostStore, requireClient } from "../../state/stores";

export interface UsageLimitsState {
  providers: UsageLimitsSnapshot[];
  loaded: boolean;
  loading: boolean;
  error: string | null;
  refreshing: AgentVendor[];
}

const providerOrder: AgentVendor[] = ["ClaudeCode", "Codex"];

export const initialUsageLimitsState: UsageLimitsState = { providers: [], loaded: false, loading: false, error: null, refreshing: [] };

export const usageLimitsStore = createStore<UsageLimitsState>(initialUsageLimitsState);

let pending: Promise<void> | null = null;

function errorMessage(error: unknown, fallback: string): string {
  return error instanceof Error ? error.message : fallback;
}

function merge(current: UsageLimitsSnapshot[], updates: UsageLimitsSnapshot[]): UsageLimitsSnapshot[] {
  const byProvider = new Map(current.map((snapshot) => [snapshot.provider, snapshot]));
  updates.forEach((snapshot) => byProvider.set(snapshot.provider, snapshot));
  return [...byProvider.values()].sort((left, right) => providerOrder.indexOf(left.provider) - providerOrder.indexOf(right.provider));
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
        providers: merge(current.providers, response.providers),
        loaded: true,
        loading: false,
        error: null
      }));
    } catch (error) {
      usageLimitsStore.set((current) => ({
        ...current,
        loading: false,
        error: errorMessage(error, "Usage limits could not be loaded.")
      }));
    } finally {
      pending = null;
    }
  })();
  pending = request;
  return request;
}

export function ensureUsageLimits(): void {
  const state = usageLimitsStore.get();
  if (!state.loaded && !state.loading) {
    void loadUsageLimits();
  }
}

export async function refreshUsageLimits(provider?: AgentVendor): Promise<void> {
  const targets = provider ? [provider] : providerOrder;
  usageLimitsStore.set((current) => ({ ...current, refreshing: [...new Set([...current.refreshing, ...targets])] }));
  try {
    const response = await requireClient().refreshUsageLimits(provider);
    usageLimitsStore.set((current) => ({ ...current, providers: merge(current.providers, response.providers), loaded: true, error: null }));
  } finally {
    usageLimitsStore.set((current) => ({ ...current, refreshing: current.refreshing.filter((candidate) => !targets.includes(candidate)) }));
  }
}

export function storeUsageLimitsSnapshot(snapshot: UsageLimitsSnapshot): void {
  usageLimitsStore.set((current) => ({ ...current, providers: merge(current.providers, [snapshot]) }));
}

export function snapshotFor(state: UsageLimitsState, provider: AgentVendor): UsageLimitsSnapshot | null {
  return state.providers.find((snapshot) => snapshot.provider === provider) ?? null;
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
