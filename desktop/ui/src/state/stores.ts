import type { ApiClient } from "../api/apiClient";
import type { AgentEvent, AgentSession } from "../api/types/agents";
import type { RadarSnapshot } from "../api/types/radar";
import type { Repository } from "../api/types/repositories";
import type { Settings } from "../api/types/settings";
import { createStore } from "./createStore";

export type HostState =
  | { kind: "starting" }
  | { kind: "connected"; client: ApiClient; streamConnected: boolean }
  | { kind: "failed"; message: string };

export interface UiState {
  newAgentOpen: boolean;
  commandMenuOpen: boolean;
  sidebarHidden: boolean;
}

export const hostStore = createStore<HostState>({ kind: "starting" });
export const repositoriesStore = createStore<Repository[]>([]);
export const radarStore = createStore<Record<string, RadarSnapshot>>({});
export const agentsStore = createStore<Record<string, AgentSession>>({});
export const agentEventsStore = createStore<Record<string, AgentEvent[]>>({});
export const settingsStore = createStore<Settings | null>(null);
export const uiStore = createStore<UiState>({ newAgentOpen: false, commandMenuOpen: false, sidebarHidden: false });

export function requireClient(): ApiClient {
  const host = hostStore.get();
  if (host.kind !== "connected") {
    throw new Error("The Laneforge host is not connected.");
  }

  return host.client;
}
