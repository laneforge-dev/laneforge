import { useEffect } from "react";
import type { AgentVendor } from "../../api/types/agents";
import type { PluginState } from "../../api/types/plugins";
import { createStore, useStore } from "../../state/createStore";
import { hostStore, requireClient } from "../../state/stores";
import { dismissPluginToastIfHealthy, showPluginToast } from "./showPluginToast";

export interface PluginsState {
  plugins: PluginState[];
  loaded: boolean;
  loading: boolean;
  rechecking: boolean;
  installing: AgentVendor[];
  removing: AgentVendor[];
  error: string | null;
}

export const initialPluginsState: PluginsState = { plugins: [], loaded: false, loading: false, rechecking: false, installing: [], removing: [], error: null };

export const pluginsStore = createStore<PluginsState>(initialPluginsState);

let announced = false;
let pending: Promise<void> | null = null;

export function resetPluginAnnouncement(): void {
  announced = false;
}

export function storePlugins(plugins: PluginState[]): void {
  pluginsStore.set((current) => ({ ...current, plugins, loaded: true, error: null }));
  dismissPluginToastIfHealthy(plugins);
  if (!announced && plugins.length > 0 && plugins.every((plugin) => plugin.status !== "Checking")) {
    announced = true;
    showPluginToast(plugins);
  }
}

export function loadPlugins(): Promise<void> {
  if (pending) {
    return pending;
  }

  pluginsStore.set((current) => ({ ...current, loading: true }));
  const request = (async () => {
    try {
      storePlugins((await requireClient().getPlugins()).plugins);
    } catch (error) {
      pluginsStore.set((current) => ({
        ...current,
        error: error instanceof Error ? error.message : "Plugin status could not be loaded."
      }));
    } finally {
      pluginsStore.set((current) => ({ ...current, loading: false }));
      pending = null;
    }
  })();
  pending = request;
  return request;
}

export async function recheckPlugins(): Promise<void> {
  pluginsStore.set((current) => ({ ...current, rechecking: true }));
  try {
    storePlugins((await requireClient().recheckPlugins()).plugins);
  } finally {
    pluginsStore.set((current) => ({ ...current, rechecking: false }));
  }
}

export async function installPlugin(vendor: AgentVendor): Promise<void> {
  pluginsStore.set((current) => ({ ...current, installing: [...current.installing, vendor] }));
  try {
    storePlugins((await requireClient().installPlugin(vendor)).plugins);
  } finally {
    pluginsStore.set((current) => ({ ...current, installing: current.installing.filter((item) => item !== vendor) }));
  }
}

export async function removePlugin(vendor: AgentVendor): Promise<void> {
  pluginsStore.set((current) => ({ ...current, removing: [...current.removing, vendor] }));
  try {
    storePlugins((await requireClient().removePlugin(vendor)).plugins);
  } finally {
    pluginsStore.set((current) => ({ ...current, removing: current.removing.filter((item) => item !== vendor) }));
  }
}

export function pluginFor(state: PluginsState, vendor: AgentVendor): PluginState | undefined {
  return state.plugins.find((plugin) => plugin.vendor === vendor);
}

export function usePlugins(): PluginsState {
  const state = useStore(pluginsStore);
  const connected = useStore(hostStore).kind === "connected";

  useEffect(() => {
    const current = pluginsStore.get();
    if (connected && !current.loaded && !current.loading && !current.error) {
      void loadPlugins();
    }
  }, [connected]);

  return state;
}
