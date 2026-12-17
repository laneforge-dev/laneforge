import { useEffect } from "react";
import type { AgentCatalog, AgentCatalogEntry } from "../../api/types/agentCatalog";
import { createStore, useStore } from "../../state/createStore";
import { hostStore, requireClient } from "../../state/stores";
import { dismissHooksToastIfHealthy, showHooksToast } from "./showHooksToast";

export interface AgentCatalogState {
  catalog: AgentCatalog | null;
  loaded: boolean;
  loading: boolean;
  checking: string[];
  installing: string[];
  removing: string[];
  error: string | null;
}

export const initialAgentCatalogState: AgentCatalogState = {
  catalog: null,
  loaded: false,
  loading: false,
  checking: [],
  installing: [],
  removing: [],
  error: null
};

export const agentCatalogStore = createStore<AgentCatalogState>(initialAgentCatalogState);

let announced = false;
let pending: Promise<void> | null = null;

export function resetHooksAnnouncement(): void {
  announced = false;
}

export function storeAgentCatalog(catalog: AgentCatalog): void {
  agentCatalogStore.set((current) => ({ ...current, catalog, loaded: true, error: null }));
  announce(catalog.agents);
}

export function storeAgentEntry(entry: AgentCatalogEntry): void {
  agentCatalogStore.set((current) => {
    if (!current.catalog) {
      return current;
    }

    const known = current.catalog.agents.some((agent) => agent.agentId === entry.agentId);
    const agents = known
      ? current.catalog.agents.map((agent) => (agent.agentId === entry.agentId ? entry : agent))
      : [...current.catalog.agents, entry];
    return { ...current, catalog: { ...current.catalog, agents } };
  });
  announce(agentCatalogStore.get().catalog?.agents ?? []);
}

function announce(agents: AgentCatalogEntry[]): void {
  dismissHooksToastIfHealthy(agents);
  if (!announced && agents.length > 0) {
    announced = true;
    showHooksToast(agents);
  }
}

export function loadAgentCatalog(): Promise<void> {
  if (pending) {
    return pending;
  }

  agentCatalogStore.set((current) => ({ ...current, loading: true }));
  const request = (async () => {
    try {
      storeAgentCatalog(await requireClient().getAgentCatalog());
    } catch (error) {
      agentCatalogStore.set((current) => ({
        ...current,
        error: error instanceof Error ? error.message : "Agent status could not be loaded."
      }));
    } finally {
      agentCatalogStore.set((current) => ({ ...current, loading: false }));
      pending = null;
    }
  })();
  pending = request;
  return request;
}

async function track(field: "checking" | "installing" | "removing", agentId: string, action: () => Promise<AgentCatalogEntry>): Promise<void> {
  agentCatalogStore.set((current) => ({ ...current, [field]: [...current[field], agentId] }));
  try {
    storeAgentEntry(await action());
  } finally {
    agentCatalogStore.set((current) => ({ ...current, [field]: current[field].filter((item) => item !== agentId) }));
  }
}

export function checkAgent(agentId: string): Promise<void> {
  return track("checking", agentId, () => requireClient().checkAgent(agentId));
}

export function installAgentHooks(agentId: string): Promise<void> {
  return track("installing", agentId, () => requireClient().installAgentHooks(agentId));
}

export function removeAgentHooks(agentId: string): Promise<void> {
  return track("removing", agentId, () => requireClient().removeAgentHooks(agentId));
}

export function catalogAgents(state: AgentCatalogState = agentCatalogStore.get()): AgentCatalogEntry[] {
  return state.catalog?.agents ?? [];
}

export function agentEntry(agentId: string, state: AgentCatalogState = agentCatalogStore.get()): AgentCatalogEntry | undefined {
  return state.catalog?.agents.find((agent) => agent.agentId === agentId);
}

export function agentLabel(agentId: string, state: AgentCatalogState = agentCatalogStore.get()): string {
  return agentEntry(agentId, state)?.displayName ?? agentId;
}

export function agentShortLabel(agentId: string, state: AgentCatalogState = agentCatalogStore.get()): string {
  return agentLabel(agentId, state).replace(" Code", "");
}

export function useAgentCatalog(): AgentCatalogState {
  const state = useStore(agentCatalogStore);
  const connected = useStore(hostStore).kind === "connected";

  useEffect(() => {
    const current = agentCatalogStore.get();
    if (connected && !current.loaded && !current.loading && !current.error) {
      void loadAgentCatalog();
    }
  }, [connected]);

  return state;
}
