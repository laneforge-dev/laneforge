import type { ApiClient } from "../api/apiClient";
import type { AgentEvent, AgentSession } from "../api/types/agents";
import type { RadarSnapshot } from "../api/types/radar";
import type { Repository } from "../api/types/repositories";
import type { SessionImportKey } from "../api/types/sessionImports";
import type { Settings } from "../api/types/settings";
import { createStore } from "./createStore";

export type HostState =
  | { kind: "starting" }
  | { kind: "connected"; client: ApiClient; streamConnected: boolean | null }
  | { kind: "failed"; message: string; recovery: HostRecovery };

export type HostRecovery = "retry" | "restart";

export interface NewLaneRequest {
  repositoryId: string | null;
  taskId?: string;
}

interface ImportSessionsRequest {
  repositoryId: string | null;
}

interface InitializeGitRequest {
  path: string;
  importKeys: SessionImportKey[];
}

interface ScanFolderRequest {
  path: string;
}

export interface UiState {
  newLane: NewLaneRequest | null;
  importSessions: ImportSessionsRequest | null;
  scanFolder: ScanFolderRequest | null;
  initializeGit: InitializeGitRequest | null;
  commandMenuOpen: boolean;
  sidebarHidden: boolean;
}

export const hostStore = createStore<HostState>({ kind: "starting" });
export const repositoriesStore = createStore<Repository[]>([]);
export const radarStore = createStore<Record<string, RadarSnapshot>>({});
export const agentsStore = createStore<Record<string, AgentSession>>({});
export const agentsLoadedStore = createStore(false);
export const agentEventsStore = createStore<Record<string, AgentEvent[]>>({});
export const agentHistoryStore = createStore<Record<string, { hasOlder: boolean }>>({});
export const settingsStore = createStore<Settings | null>(null);
export const uiStore = createStore<UiState>({
  newLane: null,
  importSessions: null,
  scanFolder: null,
  initializeGit: null,
  commandMenuOpen: false,
  sidebarHidden: storedSidebarCollapsed()
});

export function requireClient(): ApiClient {
  const host = hostStore.get();
  if (host.kind !== "connected") {
    throw new Error("The Laneforge host is not connected.");
  }

  return host.client;
}

function storedSidebarCollapsed(): boolean {
  try {
    return typeof localStorage !== "undefined" && localStorage.getItem(sidebarCollapsedKey) === "true";
  } catch {
    return false;
  }
}

export const sidebarCollapsedKey = "laneforge.sidebarCollapsed";
