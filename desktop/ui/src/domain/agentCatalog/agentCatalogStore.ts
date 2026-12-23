import { useCallback, useEffect } from "react";
import type { AgentCatalog, AgentCatalogEntry } from "../../api/types/agentCatalog";
import { t } from "@/i18n";
import { createStore, useStore, useStoreSelector } from "../../state/createStore";
import { hostStore, requireClient } from "../../state/stores";
import { refreshHooksToast, resetHooksToast, showHooksToast } from "./showHooksToast";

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
  resetHooksToast();
}

export function storeAgentCatalog(catalog: AgentCatalog): void {
  agentCatalogStore.set((current) => ({ ...current, catalog, loaded: true, error: null }));
  announce(catalog.agents);
}

function isOlder(entry: AgentCatalogEntry, existing: AgentCatalogEntry): boolean {
  return Date.parse(entry.readiness.checkedAt) < Date.parse(existing.readiness.checkedAt);
}

export function storeAgentEntry(entry: AgentCatalogEntry): void {
  agentCatalogStore.set((current) => {
    if (!current.catalog) {
      return current;
    }

    const existing = current.catalog.agents.find((agent) => agent.agentId === entry.agentId);
    if (existing && isOlder(entry, existing)) {
      return current;
    }

    const known = existing !== undefined;
    const agents = known
      ? current.catalog.agents.map((agent) => (agent.agentId === entry.agentId ? entry : agent))
      : [...current.catalog.agents, entry];
    return { ...current, catalog: { ...current.catalog, agents } };
  });
  announce(agentCatalogStore.get().catalog?.agents ?? []);
}

function announce(agents: AgentCatalogEntry[]): void {
  if (!announced && agents.length > 0) {
    announced = true;
    showHooksToast(agents);
  } else {
    refreshHooksToast(agents);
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

export function reloadAgentCatalog(): Promise<void> {
  return pending ? pending.then(loadAgentCatalog) : loadAgentCatalog();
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

const knownAgentNames: Readonly<Record<string, string>> = {
  "claude-code": "Claude",
  codex: "Codex"
};

export function agentLabel(agentId: string, state: AgentCatalogState = agentCatalogStore.get()): string {
  return agentEntry(agentId, state)?.displayName ?? knownAgentNames[agentId] ?? t("agent.unknownName");
}

export function useAgentLabel(): (agentId: string) => string {
  const state = useStore(agentCatalogStore);
  return useCallback((agentId: string) => agentLabel(agentId, state), [state]);
}

export function useAgentName(agentId: string | undefined): string | null {
  return useStoreSelector(agentCatalogStore, (state) => (agentId === undefined ? null : agentLabel(agentId, state)));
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
